<template>
  <div>
    <div class="atelier-page-header">
      <div>
        <h1 class="atelier-page-title">回收站</h1>
        <div class="atelier-page-sub">删除的图文档保留 30 天，期间可随时还原；到期自动清理，彻底删除不可恢复</div>
      </div>
    </div>

    <div class="atelier-card" style="overflow:hidden">
      <a-table :data-source="items" :columns="columns" :loading="loading" :pagination="false" row-key="id" :locale="{ emptyText: '回收站为空' }">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'deletedAt'">{{ formatTime(record.deletedAt) }}</template>
          <template v-else-if="column.key === 'remain'">
            <a-tag color="orange">剩余 {{ remainDays(record.deletedAt) }} 天</a-tag>
          </template>
          <template v-else-if="column.key === 'actions'">
            <a-space>
              <a @click="restore(record)">还原</a>
              <a style="color:#B91C1C" @click="permanentDelete(record)">彻底删除</a>
            </a-space>
          </template>
        </template>
      </a-table>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { message, Modal } from 'ant-design-vue';
import dayjs from 'dayjs';
import { http } from '../api/http';
import { formatTime } from '../utils/format';

const loading = ref(false);
const items = ref<any[]>([]);

const columns = [
  { title: '图标题', dataIndex: 'title' },
  { title: '删除时间', key: 'deletedAt', width: 170 },
  { title: '剩余期限', key: 'remain', width: 130 },
  { title: '操作', key: 'actions', width: 180, align: 'right' as const }
];

function remainDays(deletedAt?: string): number {
  if (!deletedAt) return 30;
  const elapsed = dayjs().diff(dayjs(deletedAt), 'day');
  return Math.max(0, 30 - elapsed);
}

async function load() {
  loading.value = true;
  try {
    const { data } = await http.get('/diagrams/trash');
    items.value = data.items;
  } finally {
    loading.value = false;
  }
}

async function restore(record: any) {
  await http.post(`/diagrams/${record.id}/restore`);
  message.success(`已还原“${record.title}”`);
  load();
}

function permanentDelete(record: any) {
  Modal.confirm({
    title: `彻底删除“${record.title}”？`,
    content: '彻底删除将永久销毁该图文档及其全部历史版本，此操作不可恢复。',
    okText: '确认彻底删除',
    okType: 'danger',
    cancelText: '取消',
    async onOk() {
      await http.delete(`/diagrams/${record.id}/permanent`);
      message.success('已彻底删除');
      load();
    }
  });
}

onMounted(load);
</script>
