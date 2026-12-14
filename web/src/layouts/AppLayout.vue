<template>
  <div class="app-shell">
    <aside class="sidebar">
      <div class="brand-row">
        <span class="brand-name atelier-serif">Atelier Flow</span>
        <span class="seed-pill">RBAC0</span>
      </div>

      <a-button type="primary" block size="large" class="new-btn" @click="openCreateModal">
        <template #icon><Plus :size="16" /></template>
        新建流程图
      </a-button>

      <div class="nav-section">
        <div class="nav-label">文档空间</div>
        <div class="nav-item" :class="{ active: route.name === 'my-diagrams' && !activeFolderId && !rootOnly }" @click="goDiagrams(null, false)">
          <span class="nav-left"><FileText :size="15" /> 我的全部图</span>
        </div>
        <div class="nav-item" :class="{ active: route.name === 'shared' }" @click="router.push('/shared')">
          <span class="nav-left"><Share2 :size="15" /> 与我共享</span>
        </div>
        <div class="nav-item" :class="{ active: route.name === 'trash' }" @click="router.push('/trash')">
          <span class="nav-left"><Trash2 :size="15" /> 回收站</span>
        </div>
      </div>

      <div class="nav-section folder-scroll">
        <div class="nav-label">
          <span>我的文件夹</span>
          <a class="mini-add" @click="openFolderModal()">+ 新建</a>
        </div>
        <div class="nav-item" :class="{ active: route.name === 'my-diagrams' && rootOnly }" @click="goDiagrams(null, true)">
          <span class="nav-left"><FolderOpen :size="15" /> 根目录（未归类）</span>
        </div>
        <div
          v-for="f in folders"
          :key="f.id"
          class="nav-item"
          :class="{ active: route.name === 'my-diagrams' && activeFolderId === f.id }"
          @click="goDiagrams(f.id, false)"
        >
          <span class="nav-left"><Folder :size="15" /> {{ f.name }}</span>
          <span class="folder-actions" @click.stop>
            <span class="cnt">{{ f.diagramCount }}</span>
            <a-dropdown trigger="click">
              <MoreHorizontal :size="14" class="more-icon" />
              <template #overlay>
                <a-menu>
                  <a-menu-item @click="openFolderModal(f)">重命名</a-menu-item>
                  <a-menu-item danger @click="confirmDeleteFolder(f)">删除文件夹</a-menu-item>
                </a-menu>
              </template>
            </a-dropdown>
          </span>
        </div>
      </div>

      <div v-if="isAdmin()" class="nav-section">
        <div class="nav-label">平台治理</div>
        <div class="nav-item" :class="{ active: route.name === 'admin' }" @click="router.push('/admin')">
          <span class="nav-left"><Shield :size="15" /> 系统管理与审计</span>
        </div>
      </div>

      <div class="sidebar-foot">
        <div class="user-box">
          <div class="avatar">{{ authStore.user?.displayName?.slice(0, 1) || 'U' }}</div>
          <div class="user-meta">
            <div class="user-name">{{ authStore.user?.displayName }}</div>
            <div class="user-role">{{ authStore.user?.roles.join(' / ') }}</div>
          </div>
        </div>
        <a-dropdown placement="topRight">
          <a-button type="text" size="small"><Settings :size="15" /></a-button>
          <template #overlay>
            <a-menu>
              <a-menu-item @click="pwdModalOpen = true">修改密码</a-menu-item>
              <a-menu-item danger @click="handleLogout">退出登录</a-menu-item>
            </a-menu>
          </template>
        </a-dropdown>
      </div>
    </aside>

    <main class="main-area">
      <router-view />
    </main>

    <!-- 新建流程图弹窗 -->
    <a-modal v-model:open="createModalOpen" title="新建流程图" @ok="submitCreateDiagram" :confirm-loading="creating">
      <a-form layout="vertical">
        <a-form-item label="图标题" required>
          <a-input v-model:value="newDiagramForm.title" placeholder="例如：订单状态流转图" />
        </a-form-item>
        <a-form-item label="归属文件夹">
          <a-select v-model:value="newDiagramForm.folderId" allow-clear placeholder="不选则置于根目录">
            <a-select-option v-for="f in folders" :key="f.id" :value="f.id">{{ f.name }}</a-select-option>
          </a-select>
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 新建/重命名文件夹弹窗 -->
    <a-modal v-model:open="folderModalOpen" :title="editingFolder ? '重命名文件夹' : '新建文件夹'" @ok="submitFolder">
      <a-form layout="vertical">
        <a-form-item label="文件夹名称" required>
          <a-input v-model:value="folderName" placeholder="请输入文件夹名称" />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 修改密码弹窗 (A1) -->
    <a-modal v-model:open="pwdModalOpen" title="修改密码" @ok="submitChangePassword">
      <a-form layout="vertical">
        <a-form-item label="原密码" required>
          <a-input-password v-model:value="pwdForm.oldPassword" />
        </a-form-item>
        <a-form-item label="新密码（至少 6 位）" required>
          <a-input-password v-model:value="pwdForm.newPassword" />
        </a-form-item>
      </a-form>
    </a-modal>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, provide, reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { message, Modal } from 'ant-design-vue';
import { Plus, FileText, Share2, Trash2, Folder, FolderOpen, Shield, Settings, MoreHorizontal } from 'lucide-vue-next';
import { http } from '../api/http';
import { authStore, isAdmin, logout } from '../stores/auth';

export interface FolderItem {
  id: string;
  name: string;
  diagramCount: number;
}

const router = useRouter();
const route = useRoute();
const folders = ref<FolderItem[]>([]);

const activeFolderId = computed(() => (typeof route.query.folderId === 'string' ? route.query.folderId : null));
const rootOnly = computed(() => route.query.rootOnly === '1');

async function loadFolders() {
  const { data } = await http.get<FolderItem[]>('/folders');
  folders.value = data;
}

provide('folders', folders);
provide('reloadFolders', loadFolders);

function goDiagrams(folderId: string | null, isRoot: boolean) {
  const query: Record<string, string> = {};
  if (folderId) query.folderId = folderId;
  if (isRoot) query.rootOnly = '1';
  router.push({ name: 'my-diagrams', query });
}

// 新建流程图
const createModalOpen = ref(false);
const creating = ref(false);
const newDiagramForm = reactive<{ title: string; folderId?: string }>({ title: '', folderId: undefined });

function openCreateModal() {
  newDiagramForm.title = '';
  newDiagramForm.folderId = activeFolderId.value ?? undefined;
  createModalOpen.value = true;
}

async function submitCreateDiagram() {
  if (!newDiagramForm.title.trim()) {
    message.warning('请输入图标题');
    return;
  }
  creating.value = true;
  try {
    const { data } = await http.post('/diagrams', {
      title: newDiagramForm.title.trim(),
      folderId: newDiagramForm.folderId ?? null
    });
    createModalOpen.value = false;
    await loadFolders();
    router.push(`/editor/${data.id}`);
  } finally {
    creating.value = false;
  }
}

// 文件夹管理
const folderModalOpen = ref(false);
const editingFolder = ref<FolderItem | null>(null);
const folderName = ref('');

function openFolderModal(folder?: FolderItem) {
  editingFolder.value = folder ?? null;
  folderName.value = folder?.name ?? '';
  folderModalOpen.value = true;
}

async function submitFolder() {
  if (!folderName.value.trim()) {
    message.warning('请输入文件夹名称');
    return;
  }
  if (editingFolder.value) {
    await http.put(`/folders/${editingFolder.value.id}`, { name: folderName.value.trim() });
    message.success('文件夹已重命名');
  } else {
    await http.post('/folders', { name: folderName.value.trim() });
    message.success('文件夹已创建');
  }
  folderModalOpen.value = false;
  await loadFolders();
}

function confirmDeleteFolder(f: FolderItem) {
  Modal.confirm({
    title: `删除文件夹“${f.name}”？`,
    content: '删除文件夹不会删除其中的流程图，其中的图将自动移至根目录（未归类）。',
    okText: '确认删除',
    okType: 'danger',
    cancelText: '取消',
    async onOk() {
      await http.delete(`/folders/${f.id}`);
      message.success('文件夹已删除，其中的图已移至根目录');
      await loadFolders();
      if (activeFolderId.value === f.id) goDiagrams(null, false);
    }
  });
}

// 修改密码
const pwdModalOpen = ref(false);
const pwdForm = reactive({ oldPassword: '', newPassword: '' });

async function submitChangePassword() {
  await http.post('/auth/change-password', pwdForm);
  message.success('密码已修改');
  pwdModalOpen.value = false;
  pwdForm.oldPassword = '';
  pwdForm.newPassword = '';
}

async function handleLogout() {
  await logout();
  router.replace('/login');
}

onMounted(loadFolders);
</script>

<style scoped>
.app-shell {
  display: flex;
  height: 100vh;
  overflow: hidden;
  width: 100%;
}
.sidebar {
  width: 252px;
  background: var(--bg-sidebar);
  border-right: 1px solid var(--border);
  padding: 20px 16px;
  display: flex;
  flex-direction: column;
  gap: 16px;
  flex-shrink: 0;
}
.brand-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 4px;
}
.brand-name {
  font-size: 20px;
  font-weight: 700;
}
.seed-pill {
  font-size: 11px;
  color: var(--accent);
  background: var(--accent-soft);
  padding: 2px 8px;
  border-radius: 99px;
  border: 1px solid #F0D0C3;
}
.new-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  font-weight: 600;
}
.nav-section {
  display: flex;
  flex-direction: column;
  gap: 3px;
}
.folder-scroll {
  flex: 1;
  overflow-y: auto;
}
.nav-label {
  font-size: 11.5px;
  color: var(--text-muted);
  padding: 4px 10px;
  display: flex;
  justify-content: space-between;
  align-items: center;
}
.mini-add {
  color: var(--accent);
  cursor: pointer;
}
.nav-item {
  padding: 8px 12px;
  border-radius: 8px;
  cursor: pointer;
  color: var(--text-secondary);
  display: flex;
  justify-content: space-between;
  align-items: center;
  transition: all 0.12s;
}
.nav-item:hover {
  background: rgba(38, 33, 27, 0.05);
  color: var(--text-primary);
}
.nav-item.active {
  background: #FFFFFF;
  color: var(--accent);
  font-weight: 600;
  box-shadow: 0 1px 3px rgba(38, 33, 27, 0.06);
}
.nav-left {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}
.folder-actions {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}
.cnt {
  font-size: 12px;
  color: var(--text-muted);
}
.more-icon {
  opacity: 0.65;
}
.sidebar-foot {
  padding-top: 12px;
  border-top: 1px solid var(--border);
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.user-box {
  display: flex;
  align-items: center;
  gap: 10px;
}
.avatar {
  width: 32px;
  height: 32px;
  border-radius: 50%;
  background: var(--sage);
  color: #fff;
  display: grid;
  place-items: center;
  font-weight: 600;
}
.user-name {
  font-weight: 600;
  font-size: 13px;
}
.user-role {
  font-size: 11px;
  color: var(--text-muted);
}
.main-area {
  flex: 1;
  min-width: 0;
  overflow-y: auto;
  padding: 24px 32px;
}
</style>
