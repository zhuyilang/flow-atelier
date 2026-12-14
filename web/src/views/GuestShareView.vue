<template>
  <div class="guest-page">
    <header class="guest-header">
      <div class="left">
        <span class="atelier-serif brand">Atelier Flow</span>
        <span class="sep">|</span>
        <strong>{{ diagram?.title || '只读分享浏览' }}</strong>
        <a-tag color="green">访客只读模式</a-tag>
      </div>
      <div v-if="diagram" class="meta">
        所有者：{{ diagram.ownerName }} · 版本 v{{ diagram.currentVersion }} · 更新于 {{ formatTime(diagram.updatedAt) }}
      </div>
    </header>

    <div v-if="errorMsg" class="error-box">
      <a-result status="403" title="无法访问此分享链接" :sub-title="errorMsg" />
    </div>

    <div v-else class="viewer-wrap">
      <iframe ref="iframeRef" :src="viewerUrl" class="viewer-frame" frameborder="0" />
    </div>
  </div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, ref } from 'vue';
import { useRoute } from 'vue-router';
import axios from 'axios';
import { formatTime } from '../utils/format';

const route = useRoute();
const diagram = ref<any>(null);
const errorMsg = ref('');
const iframeRef = ref<HTMLIFrameElement | null>(null);
let ready = false;

const viewerUrl = '/drawio/index.html?embed=1&proto=json&spin=1&chrome=0&lightbox=1&offline=1&lang=zh&stealth=1';

function handleMessage(event: MessageEvent) {
  if (event.origin !== window.location.origin || typeof event.data !== 'string' || !event.data.startsWith('{')) return;
  try {
    const msg = JSON.parse(event.data);
    if (msg.event === 'init') {
      ready = true;
      if (diagram.value) {
        iframeRef.value?.contentWindow?.postMessage(
          JSON.stringify({ action: 'load', xml: diagram.value.xmlContent, autosave: 0 }),
          window.location.origin
        );
      }
    }
  } catch {
    // ignore
  }
}

onMounted(async () => {
  window.addEventListener('message', handleMessage);
  try {
    const token = String(route.params.token);
    const { data } = await axios.get(`/api/public/share/${encodeURIComponent(token)}`);
    diagram.value = data;
    if (ready) {
      iframeRef.value?.contentWindow?.postMessage(
        JSON.stringify({ action: 'load', xml: data.xmlContent, autosave: 0 }),
        window.location.origin
      );
    }
  } catch (err: any) {
    errorMsg.value = err?.response?.data?.message || '分享链接无效、已过期或已被所有者撤销。';
  }
});

onBeforeUnmount(() => {
  window.removeEventListener('message', handleMessage);
});
</script>

<style scoped>
.guest-page { height: 100vh; display: flex; flex-direction: column; background: var(--bg-page); }
.guest-header {
  height: 54px; padding: 0 24px; background: #FAF8F4; border-bottom: 1px solid var(--border);
  display: flex; align-items: center; justify-content: space-between;
}
.left { display: flex; align-items: center; gap: 10px; }
.brand { font-size: 18px; font-weight: 700; }
.sep { color: var(--border-strong); }
.meta { font-size: 12.5px; color: var(--text-muted); }
.viewer-wrap { flex: 1; background: #FFFFFF; }
.viewer-frame { width: 100%; height: 100%; display: block; }
.error-box { flex: 1; display: grid; place-items: center; }
</style>
