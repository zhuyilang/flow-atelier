<template>
  <div class="editor-page">
    <header class="editor-header">
      <div class="left">
        <a-button @click="router.push('/diagrams')">← 返回列表</a-button>
        <strong class="doc-title">{{ diagram?.title || '加载中...' }}</strong>
        <a-tag v-if="diagram" color="orange">v{{ diagram.currentVersion }}</a-tag>
        <a-tag v-if="diagram?.accessRole === 'View'" color="default">只读查看</a-tag>
        <span v-if="dirty" class="dirty-dot">● 未保存</span>
      </div>

      <div class="right">
        <a-button v-if="canEdit" @click="versionOpen = true">历史版本</a-button>
        <a-dropdown v-if="canEdit">
          <a-button>导出 ▾</a-button>
          <template #overlay>
            <a-menu>
              <a-menu-item @click="exportImage('png')">导出 PNG 图片（浏览器端生成）</a-menu-item>
              <a-menu-item @click="exportImage('svg')">导出 SVG 矢量图（浏览器端生成）</a-menu-item>
              <a-menu-item @click="downloadDrawio">下载原始 .drawio 文件</a-menu-item>
            </a-menu>
          </template>
        </a-dropdown>
        <a-button v-if="isOwner" @click="shareOpen = true">分享与协作</a-button>
        <a-button v-if="canEdit" type="primary" :loading="saving" @click="requestSaveFromDrawio">
          保存
        </a-button>
      </div>
    </header>

    <div class="canvas-wrap">
      <iframe
        ref="iframeRef"
        :src="drawioUrl"
        class="drawio-frame"
        frameborder="0"
      />
    </div>

    <ShareModal
      v-if="diagram"
      v-model:open="shareOpen"
      :diagram-id="diagram.id"
      :diagram-title="diagram.title"
    />
    <VersionDrawer
      v-if="diagram"
      v-model:open="versionOpen"
      :diagram-id="diagram.id"
      :diagram-title="diagram.title"
      @rolled-back="onRolledBack"
    />
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { message, Modal } from 'ant-design-vue';
import { http } from '../api/http';
import ShareModal from '../components/ShareModal.vue';
import VersionDrawer from '../components/VersionDrawer.vue';

const route = useRoute();
const router = useRouter();
const diagramId = computed(() => String(route.params.id));

const diagram = ref<any>(null);
const iframeRef = ref<HTMLIFrameElement | null>(null);
const drawioReady = ref(false);
const saving = ref(false);
const dirty = ref(false);
const shareOpen = ref(false);
const versionOpen = ref(false);

let pendingAction: 'save' | 'png' | 'svg' | null = null;

const isOwner = computed(() => diagram.value?.accessRole === 'Owner');
const canEdit = computed(() => diagram.value?.accessRole === 'Owner' || diagram.value?.accessRole === 'Edit');

/**
 * 自托管 draw.io 集成地址（8.1 集成验收：离线内网、无外部云存储入口、无无关菜单）。
 */
const drawioUrl = computed(() => {
  const base = '/drawio/index.html';
  const params = new URLSearchParams({
    embed: '1',
    proto: 'json',
    spin: '1',
    ui: 'min',
    lang: 'zh',
    offline: '1',
    noSaveBtn: '1',
    noExitBtn: '1',
    libraries: '1',
    stealth: '1'
  });
  if (diagram.value?.accessRole === 'View') {
    params.set('chrome', '0');
  }
  return `${base}?${params.toString()}`;
});

function postToDrawio(payload: Record<string, any>) {
  iframeRef.value?.contentWindow?.postMessage(JSON.stringify(payload), window.location.origin);
}

async function loadDiagram() {
  const { data } = await http.get(`/diagrams/${diagramId.value}`);
  diagram.value = data;
  dirty.value = false;
  if (drawioReady.value) {
    postToDrawio({ action: 'load', xml: data.xmlContent, autosave: 0 });
  }
}

function requestSaveFromDrawio() {
  if (!drawioReady.value) {
    message.warning('绘图内核尚未加载完成，请确认已部署本地 third-party/drawio 资源');
    return;
  }
  pendingAction = 'save';
  postToDrawio({ action: 'export', format: 'xml' });
}

function exportImage(fmt: 'png' | 'svg') {
  if (!drawioReady.value) {
    message.warning('绘图内核尚未就绪');
    return;
  }
  pendingAction = fmt;
  postToDrawio({ action: 'export', format: fmt === 'png' ? 'xmlpng' : 'xmlsvg' });
}

async function downloadDrawio() {
  if (!diagram.value) return;
  const blob = new Blob([diagram.value.xmlContent], { type: 'application/xml;charset=utf-8' });
  triggerDownload(blob, `${diagram.value.title}.drawio`);
}

function triggerDownload(blob: Blob, filename: string) {
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}

async function saveXmlToServer(xml: string, forceOverwrite = false) {
  if (!diagram.value) return;
  saving.value = true;
  try {
    const { data } = await http.put(`/diagrams/${diagram.value.id}/save`, {
      xmlContent: xml,
      baseVersion: diagram.value.currentVersion,
      forceOverwrite
    });
    diagram.value = data;
    dirty.value = false;
    message.success(`保存成功，已生成快照 v${data.currentVersion}`);
  } catch (err: any) {
    // R6 并发保存冲突提示：由用户选择放弃或强制覆盖，绝不静默覆盖
    if (err?.response?.status === 409 && err?.response?.data?.code === 'VERSION_CONFLICT') {
      const serverVer = err.response.data.details?.serverVersion;
      Modal.confirm({
        title: '检测到并发保存冲突',
        content: `该图在您编辑期间已被更新至版本 v${serverVer}（您当前基于 v${diagram.value.currentVersion} 编辑）。是否使用您的内容强制覆盖？`,
        okText: '强制覆盖保存',
        okType: 'danger',
        cancelText: '放弃修改并重新加载',
        onOk: () => saveXmlToServer(xml, true),
        onCancel: () => loadDiagram()
      });
    }
  } finally {
    saving.value = false;
  }
}

function onRolledBack(updatedDetail: any) {
  diagram.value = updatedDetail;
  dirty.value = false;
  if (drawioReady.value) {
    postToDrawio({ action: 'load', xml: updatedDetail.xmlContent, autosave: 0 });
  }
}

function handleMessage(event: MessageEvent) {
  if (event.origin !== window.location.origin) return;
  if (typeof event.data !== 'string' || !event.data.startsWith('{')) return;

  let msg: any;
  try {
    msg = JSON.parse(event.data);
  } catch {
    return;
  }

  if (msg.event === 'init') {
    drawioReady.value = true;
    if (diagram.value) {
      postToDrawio({ action: 'load', xml: diagram.value.xmlContent, autosave: 0 });
    }
  } else if (msg.event === 'change' || msg.event === 'autosave') {
    dirty.value = true;
  } else if (msg.event === 'export') {
    if (pendingAction === 'save') {
      pendingAction = null;
      saveXmlToServer(msg.xml || msg.data);
    } else if (pendingAction === 'png' && msg.data) {
      pendingAction = null;
      const a = document.createElement('a');
      a.href = msg.data;
      a.download = `${diagram.value?.title || 'diagram'}.png`;
      a.click();
    } else if (pendingAction === 'svg' && msg.data) {
      pendingAction = null;
      const a = document.createElement('a');
      a.href = msg.data;
      a.download = `${diagram.value?.title || 'diagram'}.svg`;
      a.click();
    }
  }
}

onMounted(() => {
  window.addEventListener('message', handleMessage);
  loadDiagram();
});

onBeforeUnmount(() => {
  window.removeEventListener('message', handleMessage);
});
</script>

<style scoped>
.editor-page {
  height: 100vh;
  display: flex;
  flex-direction: column;
  background: var(--bg-page);
}
.editor-header {
  height: 54px;
  padding: 0 20px;
  background: #FAF8F4;
  border-bottom: 1px solid var(--border);
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-shrink: 0;
}
.left, .right { display: flex; align-items: center; gap: 10px; }
.doc-title { font-size: 15px; color: var(--text-primary); }
.dirty-dot { font-size: 12px; color: var(--accent); }
.canvas-wrap { flex: 1; position: relative; background: #FFFFFF; }
.drawio-frame { width: 100%; height: 100%; display: block; }
</style>
