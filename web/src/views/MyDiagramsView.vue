<template>
  <div>
    <div class="atelier-page-header">
      <div>
        <h1 class="atelier-page-title">{{ headerTitle }}</h1>
        <div class="atelier-page-sub">默认私有存储 · 支持多维检索、版本快照与协作者授权</div>
      </div>
      <div style="display:flex;gap:10px;">
        <input ref="fileInput" type="file" accept=".drawio,.xml" style="display:none" @change="handleImportFile" />
        <a-button @click="fileInput?.click()">
          <template #icon><Upload :size="14" /></template>
          导入 .drawio
        </a-button>
      </div>
    </div>

    <!-- 搜索筛选区 -->
    <div class="atelier-card filter-bar">
      <div class="filter-left">
        <a-input v-model:value="query.keyword" placeholder="按图标题搜索..." style="width:220px" allow-clear @press-enter="search" />
        <a-range-picker v-model:value="dateRange" style="width:240px" />
        <a-select v-model:value="query.sortBy" style="width:150px" @change="search">
          <a-select-option value="updatedAt">按更新时间</a-select-option>
          <a-select-option value="createdAt">按创建时间</a-select-option>
          <a-select-option value="title">按标题排序</a-select-option>
        </a-select>
        <a-button type="primary" @click="search">查询</a-button>
        <a-button @click="resetQuery">重置</a-button>
      </div>
      <a-segmented v-model:value="viewMode" :options="[{ label: '卡片', value: 'card' }, { label: '表格', value: 'table' }]" />
    </div>

    <!-- 空态提示 -->
    <div v-if="!loading && items.length === 0" class="atelier-card empty-box">
      <a-empty description="当前目录下暂无流程图，点击左侧「新建流程图」或右上角「导入 .drawio」开始绘制" />
    </div>

    <!-- 卡片视图 -->
    <div v-else-if="viewMode === 'card'" class="card-grid">
      <div v-for="item in items" :key="item.id" class="doc-card atelier-card">
        <div class="thumb" @click="router.push(`/editor/${item.id}`)">
          <a-tag v-if="item.hasActiveShareLink" color="green" class="thumb-tag">链接有效 · {{ item.shareVisitCount }}次</a-tag>
          <a-tag v-else-if="item.collaboratorCount > 0" color="orange" class="thumb-tag">协作者 {{ item.collaboratorCount }} 人</a-tag>
          <a-tag v-else class="thumb-tag">仅自己可见</a-tag>
          <svg width="160" height="64" viewBox="0 0 160 64">
            <rect x="6" y="18" width="48" height="28" rx="6" fill="#FBF0EB" stroke="#B8522E" stroke-width="1.4"/>
            <path d="M54 32 L100 32" stroke="#938879" stroke-width="1.4"/>
            <rect x="102" y="18" width="52" height="28" rx="6" fill="#ECF5F2" stroke="#2F6F5E" stroke-width="1.4"/>
          </svg>
        </div>
        <div class="card-body">
          <div class="card-title" @click="router.push(`/editor/${item.id}`)">{{ item.title }}</div>
          <div class="card-meta">
            <span>{{ emptyText(item.folderName) }}</span>
            <span>{{ formatTime(item.updatedAt) }}</span>
          </div>
        </div>
        <div class="card-foot">
          <span class="ver-text">v{{ item.currentVersion }} · {{ formatBytes(item.xmlSizeBytes) }}</span>
          <div>
            <a-button type="link" size="small" @click="openShare(item)">分享</a-button>
            <a-button type="link" size="small" @click="openVersions(item)">版本</a-button>
            <a-dropdown trigger="click">
              <a-button type="link" size="small">更多</a-button>
              <template #overlay>
                <a-menu>
                  <a-menu-item @click="openRename(item)">重命名</a-menu-item>
                  <a-menu-item @click="openMove(item)">移动至文件夹</a-menu-item>
                  <a-menu-item @click="copyDiagram(item)">另存为副本</a-menu-item>
                  <a-menu-item danger @click="softDelete(item)">移入回收站</a-menu-item>
                </a-menu>
              </template>
            </a-dropdown>
          </div>
        </div>
      </div>
    </div>

    <!-- 表格视图 -->
    <div v-else class="atelier-card" style="overflow:hidden">
      <a-table :data-source="items" :columns="columns" :loading="loading" :pagination="false" row-key="id">
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'title'">
            <a class="table-title" @click="router.push(`/editor/${record.id}`)">{{ record.title }}</a>
          </template>
          <template v-else-if="column.key === 'folder'">{{ emptyText(record.folderName) }}</template>
          <template v-else-if="column.key === 'share'">
            <a-tag v-if="record.hasActiveShareLink" color="green">链接有效 · {{ record.shareVisitCount }}次</a-tag>
            <a-tag v-else-if="record.collaboratorCount > 0" color="orange">协作者 {{ record.collaboratorCount }} 人</a-tag>
            <a-tag v-else>仅自己可见</a-tag>
          </template>
          <template v-else-if="column.key === 'version'">v{{ record.currentVersion }}</template>
          <template v-else-if="column.key === 'updatedAt'">{{ formatTime(record.updatedAt) }}</template>
          <template v-else-if="column.key === 'actions'">
            <a-space>
              <a @click="router.push(`/editor/${record.id}`)">编辑</a>
              <a @click="openShare(record)">分享</a>
              <a @click="openVersions(record)">版本</a>
              <a @click="openRename(record)">重命名</a>
              <a @click="openMove(record)">移动</a>
              <a style="color:#B91C1C" @click="softDelete(record)">删除</a>
            </a-space>
          </template>
        </template>
      </a-table>
    </div>

    <div v-if="total > 0" style="display:flex;justify-content:flex-end;margin-top:16px;">
      <a-pagination
        v-model:current="query.page"
        :total="total"
        :page-size="query.pageSize"
        :show-total="(t: number) => `共 ${t} 张图`"
        @change="load"
      />
    </div>

    <!-- 重命名弹窗 -->
    <a-modal v-model:open="renameOpen" title="重命名图文档" @ok="submitRename">
      <a-input v-model:value="renameTitle" placeholder="输入新的图标题" />
    </a-modal>

    <!-- 移动文件夹弹窗 -->
    <a-modal v-model:open="moveOpen" title="移动至文件夹" @ok="submitMove">
      <a-select v-model:value="moveFolderId" allow-clear style="width:100%" placeholder="留空表示移至根目录">
        <a-select-option v-for="f in folders" :key="f.id" :value="f.id">{{ f.name }}</a-select-option>
      </a-select>
    </a-modal>

    <ShareModal v-model:open="shareOpen" :diagram-id="activeDoc.id" :diagram-title="activeDoc.title" @changed="load" />
    <VersionDrawer v-model:open="versionOpen" :diagram-id="activeDoc.id" :diagram-title="activeDoc.title" @rolled-back="load" />
  </div>
</template>

<script setup lang="ts">
import { computed, inject, reactive, ref, watch, type Ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { message } from 'ant-design-vue';
import { Upload } from 'lucide-vue-next';
import type { Dayjs } from 'dayjs';
import { http } from '../api/http';
import { emptyText, formatBytes, formatTime } from '../utils/format';
import ShareModal from '../components/ShareModal.vue';
import VersionDrawer from '../components/VersionDrawer.vue';
import type { FolderItem } from '../layouts/AppLayout.vue';

const router = useRouter();
const route = useRoute();
const folders = inject<Ref<FolderItem[]>>('folders', ref([]));
const reloadFolders = inject<() => Promise<void>>('reloadFolders', async () => {});

const viewMode = ref<'card' | 'table'>('card');
const loading = ref(false);
const items = ref<any[]>([]);
const total = ref(0);
const dateRange = ref<[Dayjs, Dayjs] | null>(null);
const fileInput = ref<HTMLInputElement | null>(null);

const query = reactive({ keyword: '', sortBy: 'updatedAt', page: 1, pageSize: 12 });

const headerTitle = computed(() => {
  if (route.query.rootOnly === '1') return '根目录（未归类）';
  if (typeof route.query.folderId === 'string') {
    return folders.value.find((f) => f.id === route.query.folderId)?.name ?? '文件夹';
  }
  return '我的全部图';
});

const columns = [
  { title: '图标题', key: 'title' },
  { title: '所属文件夹', key: 'folder', width: 150 },
  { title: '共享状态', key: 'share', width: 150 },
  { title: '版本', key: 'version', width: 80 },
  { title: '最后更新', key: 'updatedAt', width: 160 },
  { title: '操作', key: 'actions', width: 260, align: 'right' as const }
];

async function load() {
  loading.value = true;
  try {
    const params: Record<string, any> = {
      keyword: query.keyword || undefined,
      sortBy: query.sortBy,
      desc: true,
      page: query.page,
      pageSize: query.pageSize
    };
    if (route.query.rootOnly === '1') params.rootOnly = true;
    else if (typeof route.query.folderId === 'string') params.folderId = route.query.folderId;
    if (dateRange.value?.[0]) params.createdFrom = dateRange.value[0].startOf('day').toISOString();
    if (dateRange.value?.[1]) params.createdTo = dateRange.value[1].endOf('day').toISOString();

    const { data } = await http.get('/diagrams/my', { params });
    items.value = data.items;
    total.value = data.total;
  } finally {
    loading.value = false;
  }
}

function search() {
  query.page = 1;
  load();
}

function resetQuery() {
  query.keyword = '';
  dateRange.value = null;
  query.sortBy = 'updatedAt';
  query.page = 1;
  load();
}

watch(() => [route.query.folderId, route.query.rootOnly], () => {
  query.page = 1;
  load();
}, { immediate: true });

// 导入 .drawio (F2)
async function handleImportFile(e: Event) {
  const input = e.target as HTMLInputElement;
  const file = input.files?.[0];
  if (!file) return;
  const text = await file.text();
  const title = file.name.replace(/\.(drawio|xml)$/i, '') || '导入的流程图';
  const folderId = typeof route.query.folderId === 'string' ? route.query.folderId : null;
  const { data } = await http.post('/diagrams', { title, folderId, xmlContent: text });
  input.value = '';
  message.success(`已导入“${data.title}”`);
  await reloadFolders();
  router.push(`/editor/${data.id}`);
}

// 重命名、移动、复制、删除、分享、版本
const activeDoc = reactive({ id: '', title: '' });
const renameOpen = ref(false);
const renameTitle = ref('');
const moveOpen = ref(false);
const moveFolderId = ref<string | undefined>(undefined);
const shareOpen = ref(false);
const versionOpen = ref(false);

function openRename(item: any) {
  activeDoc.id = item.id;
  renameTitle.value = item.title;
  renameOpen.value = true;
}
async function submitRename() {
  await http.put(`/diagrams/${activeDoc.id}/rename`, { title: renameTitle.value });
  message.success('已重命名');
  renameOpen.value = false;
  load();
}

function openMove(item: any) {
  activeDoc.id = item.id;
  moveFolderId.value = item.folderId ?? undefined;
  moveOpen.value = true;
}
async function submitMove() {
  await http.put(`/diagrams/${activeDoc.id}/move`, { folderId: moveFolderId.value ?? null });
  message.success('已移动');
  moveOpen.value = false;
  await reloadFolders();
  load();
}

async function copyDiagram(item: any) {
  await http.post(`/diagrams/${item.id}/copy`, { newTitle: `${item.title} - 副本`, folderId: item.folderId });
  message.success('已另存为副本');
  await reloadFolders();
  load();
}

async function softDelete(item: any) {
  await http.delete(`/diagrams/${item.id}`);
  message.success('已移入回收站（保留 30 天）');
  await reloadFolders();
  load();
}

function openShare(item: any) {
  activeDoc.id = item.id;
  activeDoc.title = item.title;
  shareOpen.value = true;
}

function openVersions(item: any) {
  activeDoc.id = item.id;
  activeDoc.title = item.title;
  versionOpen.value = true;
}
</script>

<style scoped>
.filter-bar {
  padding: 12px 16px;
  margin-bottom: 18px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
}
.filter-left { display: flex; gap: 10px; align-items: center; flex-wrap: wrap; }
.empty-box { padding: 56px 20px; }
.card-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 18px; }
.doc-card { overflow: hidden; display: flex; flex-direction: column; transition: transform 0.15s, box-shadow 0.15s; }
.doc-card:hover { transform: translateY(-2px); box-shadow: 0 10px 24px rgba(38, 33, 27, 0.07); }
.thumb {
  height: 120px; background: #FCFBF9; border-bottom: 1px solid var(--border);
  display: grid; place-items: center; cursor: pointer; position: relative;
}
.thumb-tag { position: absolute; top: 10px; right: 10px; margin: 0; }
.card-body { padding: 14px 16px; display: flex; flex-direction: column; gap: 6px; }
.card-title { font-weight: 600; font-size: 14.5px; cursor: pointer; }
.card-title:hover { color: var(--accent); }
.card-meta { font-size: 12px; color: var(--text-muted); display: flex; justify-content: space-between; }
.card-foot {
  padding: 8px 14px; border-top: 1px solid #F3EFE8; background: #FDFCFA;
  display: flex; justify-content: space-between; align-items: center;
}
.ver-text { font-size: 12px; color: var(--text-muted); }
.table-title { font-weight: 600; color: var(--text-primary); }
.table-title:hover { color: var(--accent); }
</style>
