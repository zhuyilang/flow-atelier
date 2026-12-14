<template>
  <div>
    <div class="atelier-page-header">
      <div>
        <h1 class="atelier-page-title">与我共享</h1>
        <div class="atelier-page-sub">其他用户授予您「查看」或「编辑」权限的图文档（编辑权不含删除、分享与转交）</div>
      </div>
    </div>

    <div class="atelier-card" style="overflow:hidden">
      <a-table :data-source="items" :columns="columns" :loading="loading" :pagination="false" row-key="id" :locale="{ emptyText: '暂无他人共享给您的流程图' }">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'title'">
            <a style="font-weight:600;color:var(--text-primary)" @click="router.push(`/editor/${record.id}`)">{{ record.title }}</a>
          </template>
          <template v-else-if="column.key === 'accessRole'">
            <a-tag :color="record.accessRole === 'Edit' ? 'green' : 'default'">
              {{ record.accessRole === 'Edit' ? '可编辑' : '仅查看' }}
            </a-tag>
          </template>
          <template v-else-if="column.key === 'updatedAt'">{{ formatTime(record.updatedAt) }}</template>
          <template v-else-if="column.key === 'actions'">
            <a-space>
              <a @click="router.push(`/editor/${record.id}`)">{{ record.accessRole === 'Edit' ? '打开编辑' : '只读查看' }}</a>
              <a v-if="record.accessRole === 'Edit'" @click="copyToMine(record)">另存为我的副本</a>
            </a-space>
          </template>
        </template>
      </a-table>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { message } from 'ant-design-vue';
import { http } from '../api/http';
import { formatTime } from '../utils/format';

const router = useRouter();
const loading = ref(false);
const items = ref<any[]>([]);

const columns = [
  { title: '图标题', key: 'title' },
  { title: '所有者', dataIndex: 'ownerName', width: 140 },
  { title: '我的权限', key: 'accessRole', width: 120 },
  { title: '最后更新', key: 'updatedAt', width: 170 },
  { title: '操作', key: 'actions', width: 210, align: 'right' as const }
];

async function load() {
  loading.value = true;
  try {
    const { data } = await http.get('/diagrams/shared');
    items.value = data.items;
  } finally {
    loading.value = false;
  }
}

async function copyToMine(record: any) {
  await http.post(`/diagrams/${record.id}/copy`, { newTitle: `${record.title} - 副本` });
  message.success('已复制为您的副本，可在「我的全部图」中查看');
}

onMounted(load);
</script>
