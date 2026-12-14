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
            <a-button v-if="index > 0" type="link" size="small" @click="confirmRollback(item.versionNumber)">
              回滚至此版
            </a-button>
          </template>
        </a-list-item>
      </template>
    </a-list>
  </a-drawer>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue';
import { message, Modal } from 'ant-design-vue';
import { http } from '../api/http';
import { formatBytes, formatTime } from '../utils/format';

const props = defineProps<{ open: boolean; diagramId: string; diagramTitle: string }>();
const emit = defineEmits<{ (e: 'update:open', val: boolean): void; (e: 'rolled-back', detail: any): void }>();

const loading = ref(false);
const versions = ref<any[]>([]);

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
