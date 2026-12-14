<template>
  <a-drawer :open="open" :title="`版本历史（保留最近 20 版）— ${diagramTitle}`" width="460" @close="emit('update:open', false)">
    <a-alert
      type="info"
      show-icon
      style="margin-bottom:14px"
      message="每次保存自动生成快照，超出 20 版按时间淘汰；回滚会生成新版本，不销毁历史记录。"
    />

    <a-list :loading="loading" :data-source="versions" :locale="{ emptyText: '暂无历史版本' }">
      <template #renderItem="{ item, index }">
        <a-list-item>
          <a-list-item-meta
            :title="`v${item.versionNumber}${index === 0 ? '（当前版本）' : ''}`"
            :description="`${item.savedByName} · ${formatTime(item.createdAt)} · ${formatBytes(item.xmlSizeBytes)}${item.note ? ' · ' + item.note : ''}`"
          />
          <template #actions>
            <a-button type="link" size="small" @click="openPreview(item.versionNumber)">
              预览
            </a-button>
            <a-button v-if="index > 0" type="link" size="small" @click="confirmRollback(item.versionNumber)">
              回滚至此版
            </a-button>
          </template>
        </a-list-item>
      </template>
    </a-list>

    <!-- D2: 历史版本只读预览弹窗 -->
    <a-modal
      v-model:open="previewOpen"
      :title="`只读预览 — ${diagramTitle} (v${previewVersion})`"
      width="880px"
      :footer="null"
      destroy-on-close
    >
      <div style="height:520px;border:1px solid var(--border);border-radius:8px;overflow:hidden;background:#fff;">
        <iframe
          v-if="previewOpen"
          ref="previewIframeRef"
          :src="viewerUrl"
          style="width:100%;height:100%;border:none;display:block;"
        />
      </div>
    </a-modal>
  </a-drawer>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { message, Modal } from 'ant-design-vue';
import { http } from '../api/http';
import { formatBytes, formatTime } from '../utils/format';

const props = defineProps<{ open: boolean; diagramId: string; diagramTitle: string }>();
const emit = defineEmits<{ (e: 'update:open', val: boolean): void; (e: 'rolled-back', detail: any): void }>();

const loading = ref(false);
const versions = ref<any[]>([]);

const previewOpen = ref(false);
const previewVersion = ref<number>(0);
const previewXml = ref('');
const previewIframeRef = ref<HTMLIFrameElement | null>(null);
const viewerUrl = '/drawio/index.html?embed=1&proto=json&spin=1&chrome=0&lightbox=1&offline=1&lang=zh&stealth=1';

function handlePreviewMessage(event: MessageEvent) {
  if (!previewOpen.value || event.origin !== window.location.origin) return;
  if (typeof event.data !== 'string' || !event.data.startsWith('{')) return;
  try {
    const msg = JSON.parse(event.data);
    if (msg.event === 'init' && previewXml.value) {
      previewIframeRef.value?.contentWindow?.postMessage(
        JSON.stringify({ action: 'load', xml: previewXml.value, autosave: 0 }),
        window.location.origin
      );
    }
  } catch {
    // ignore
  }
}

async function openPreview(ver: number) {
  const { data } = await http.get(`/diagrams/${props.diagramId}/versions/${ver}`);
  previewVersion.value = ver;
  previewXml.value = data.xmlContent;
  previewOpen.value = true;
}

onMounted(() => window.addEventListener('message', handlePreviewMessage));
onBeforeUnmount(() => window.removeEventListener('message', handlePreviewMessage));

async function load() {
  if (!props.diagramId) return;
  loading.value = true;
  try {
    const { data } = await http.get(`/diagrams/${props.diagramId}/versions`);
    versions.value = data;
  } finally {
    loading.value = false;
  }
}

watch(() => props.open, (v) => { if (v) load(); });

function confirmRollback(ver: number) {
  Modal.confirm({
    title: `确认回滚到版本 v${ver}？`,
    content: '回滚将以该版本内容生成一个全新的当前版本，所有已有历史快照均会保留。',
    okText: '确认回滚',
    cancelText: '取消',
    async onOk() {
      const { data } = await http.post(`/diagrams/${props.diagramId}/versions/${ver}/rollback`);
      message.success(`已回滚至 v${ver}，生成新版本 v${data.currentVersion}`);
      await load();
      emit('rolled-back', data);
    }
  });
}
</script>
