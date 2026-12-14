<template>
  <div>
    <div class="atelier-page-header">
      <div>
        <h1 class="atelier-page-title">系统管理与审计（RBAC0）</h1>
        <div class="atelier-page-sub">用户管理、内置角色权限配置、全站图文档元数据审计与操作日志</div>
      </div>
    </div>

    <div class="atelier-card" style="padding:16px 20px;">
      <a-tabs v-model:activeKey="activeTab" @change="onTabChange">
        <!-- A2 + A5: 用户管理 -->
        <a-tab-pane v-if="hasPermission('admin.user_manage')" key="users" tab="用户管理">
          <div style="display:flex;justify-content:space-between;margin-bottom:14px;">
            <a-space>
              <a-input v-model:value="userKeyword" placeholder="搜索用户名或显示名" style="width:220px" allow-clear @press-enter="loadUsers" />
              <a-button type="primary" @click="loadUsers">搜索</a-button>
            </a-space>
            <a-button type="primary" @click="createUserOpen = true">+ 新增用户</a-button>
          </div>

          <a-table :data-source="users" :columns="userCols" :pagination="false" row-key="id">
            <template #bodyCell="{ column, record }">
              <template v-if="column.key === 'roles'">
                <a-tag v-for="r in record.roles" :key="r" color="orange">{{ r }}</a-tag>
              </template>
              <template v-else-if="column.key === 'enabled'">
                <a-tag :color="record.enabled ? 'green' : 'red'">{{ record.enabled ? '正常' : '已停用' }}</a-tag>
              </template>
              <template v-else-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
              <template v-else-if="column.key === 'actions'">
                <a-space>
                  <a @click="openAssignRoles(record)">授角色</a>
                  <a @click="openResetPwd(record)">重置密码</a>
                  <a @click="toggleUser(record)">{{ record.enabled ? '停用' : '启用' }}</a>
                </a-space>
              </template>
            </template>
          </a-table>
        </a-tab-pane>

        <!-- A3 + A4: 角色与权限 -->
        <a-tab-pane v-if="hasPermission('admin.user_manage')" key="roles" tab="角色与权限矩阵">
          <a-alert
            type="info"
            show-icon
            style="margin-bottom:14px"
            message="系统内置 Guest、User、Admin 三类角色，不可增删改名；可在下方维护角色与 11 个权限点的对应关系。"
          />
          <a-table :data-source="roles" :columns="roleCols" :pagination="false" row-key="id">
            <template #bodyCell="{ column, record }">
              <template v-if="column.key === 'perms'">
                <a-tag v-for="p in record.permissionCodes" :key="p" style="margin-bottom:4px">{{ p }}</a-tag>
              </template>
              <template v-else-if="column.key === 'actions'">
                <a @click="openRolePerms(record)">配置权限</a>
              </template>
            </template>
          </a-table>
        </a-tab-pane>

        <!-- 全站图文档元数据（角色边界：不可预览内容） -->
        <a-tab-pane v-if="hasPermission('admin.metadata_view')" key="metadata" tab="全站图文档元数据">
          <a-alert
            type="warning"
            show-icon
            style="margin-bottom:14px"
            message="角色边界保护：管理员仅可查看全站图文档元数据（标题、创建者、体积、时间），不可读取、导出或预览他人图的绘制内容。"
          />
          <div style="margin-bottom:14px;display:flex;gap:8px;">
            <a-input v-model:value="metaKeyword" placeholder="按图标题或创建者搜索" style="width:240px" allow-clear @press-enter="loadMetadata" />
            <a-button type="primary" @click="loadMetadata">查询</a-button>
          </div>
          <a-table :data-source="metadataList" :columns="metaCols" :pagination="false" row-key="id">
            <template #bodyCell="{ column, record }">
              <template v-if="column.key === 'size'">{{ formatBytes(record.xmlSizeBytes) }}</template>
              <template v-else-if="column.key === 'status'">
                <a-tag :color="record.isDeleted ? 'red' : 'green'">{{ record.isDeleted ? '回收站' : '正常' }}</a-tag>
              </template>
              <template v-else-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
              <template v-else-if="column.key === 'updatedAt'">{{ formatTime(record.updatedAt) }}</template>
              <template v-else-if="column.key === 'content'"><span style="color:var(--text-muted)">—（无权查看）</span></template>
            </template>
          </a-table>
        </a-tab-pane>

        <!-- A6: 操作日志 -->
        <a-tab-pane v-if="hasPermission('admin.log_view')" key="logs" tab="操作日志">
          <div style="margin-bottom:14px;display:flex;gap:10px;flex-wrap:wrap;">
            <a-input v-model:value="logQuery.operatorName" placeholder="操作人用户名" style="width:180px" allow-clear />
            <a-select v-model:value="logQuery.targetType" placeholder="对象类型" allow-clear style="width:150px">
              <a-select-option value="Diagram">Diagram</a-select-option>
              <a-select-option value="Folder">Folder</a-select-option>
              <a-select-option value="ShareLink">ShareLink</a-select-option>
              <a-select-option value="User">User</a-select-option>
              <a-select-option value="Role">Role</a-select-option>
            </a-select>
            <a-range-picker v-model:value="logDateRange" style="width:240px" />
            <a-button type="primary" @click="loadLogs">查询日志</a-button>
            <a-button @click="resetLogs">重置</a-button>
          </div>
          <a-table :data-source="logs" :columns="logCols" :pagination="false" row-key="id">
            <template #bodyCell="{ column, record }">
              <template v-if="column.key === 'createdAt'">{{ formatTime(record.createdAt) }}</template>
              <template v-else-if="column.key === 'targetName'">{{ emptyText(record.targetName) }}</template>
              <template v-else-if="column.key === 'detail'">{{ emptyText(record.detail) }}</template>
            </template>
          </a-table>
        </a-tab-pane>
      </a-tabs>
    </div>

    <!-- 新增用户弹窗 -->
    <a-modal v-model:open="createUserOpen" title="新增用户" @ok="submitCreateUser">
      <a-form layout="vertical">
        <a-form-item label="用户名" required><a-input v-model:value="newUser.userName" /></a-form-item>
        <a-form-item label="显示名" required><a-input v-model:value="newUser.displayName" /></a-form-item>
        <a-form-item label="初始密码（至少 6 位）" required><a-input-password v-model:value="newUser.password" /></a-form-item>
      </a-form>
    </a-modal>

    <!-- 分配角色弹窗 -->
    <a-modal v-model:open="assignRoleOpen" title="用户授角色" @ok="submitAssignRoles">
      <a-checkbox-group v-model:value="selectedRoleIds" style="display:flex;flex-direction:column;gap:8px;">
        <a-checkbox v-for="r in assignableRoles" :key="r.id" :value="r.id">{{ r.name }} — {{ r.description }}</a-checkbox>
      </a-checkbox-group>
    </a-modal>

    <!-- 角色授权弹窗 -->
    <a-modal v-model:open="rolePermOpen" :title="`配置权限 — ${editingRole?.name}`" width="560px" @ok="submitRolePerms">
      <a-checkbox-group v-model:value="selectedPermIds" style="display:flex;flex-direction:column;gap:8px;">
        <a-checkbox v-for="p in permissions" :key="p.id" :value="p.id">
          <code>{{ p.code }}</code> — {{ p.description }}
        </a-checkbox>
      </a-checkbox-group>
    </a-modal>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { message, Modal } from 'ant-design-vue';
import type { Dayjs } from 'dayjs';
import { http } from '../api/http';
import { hasPermission } from '../stores/auth';
import { emptyText, formatBytes, formatTime } from '../utils/format';

const activeTab = ref('users');
const users = ref<any[]>([]);
const roles = ref<any[]>([]);
const permissions = ref<any[]>([]);
const metadataList = ref<any[]>([]);
const logs = ref<any[]>([]);

const userKeyword = ref('');
const metaKeyword = ref('');
const logQuery = reactive({ operatorName: '', targetType: undefined as string | undefined });
const logDateRange = ref<[Dayjs, Dayjs] | null>(null);

const assignableRoles = computed(() => roles.value.filter((r) => r.name !== 'Guest'));

const userCols = [
  { title: '用户名', dataIndex: 'userName' },
  { title: '显示名', dataIndex: 'displayName' },
  { title: '角色', key: 'roles' },
  { title: '状态', key: 'enabled', width: 90 },
  { title: '创建时间', key: 'createdAt', width: 160 },
  { title: '操作', key: 'actions', width: 220, align: 'right' as const }
];

const roleCols = [
  { title: '角色名称', dataIndex: 'name', width: 120 },
  { title: '说明', dataIndex: 'description', width: 260 },
  { title: '已授权限点', key: 'perms' },
  { title: '操作', key: 'actions', width: 100, align: 'right' as const }
];

const metaCols = [
  { title: '图标题', dataIndex: 'title' },
  { title: '创建者', dataIndex: 'ownerDisplayName', width: 120 },
  { title: '体积', key: 'size', width: 100 },
  { title: '版本', dataIndex: 'currentVersion', width: 70 },
  { title: '状态', key: 'status', width: 90 },
  { title: '创建时间', key: 'createdAt', width: 155 },
  { title: '更新时间', key: 'updatedAt', width: 155 },
  { title: '绘制内容', key: 'content', width: 120 }
];

const logCols = [
  { title: '时间', key: 'createdAt', width: 160 },
  { title: '操作人', dataIndex: 'operatorName', width: 110 },
  { title: '动作', dataIndex: 'action', width: 160 },
  { title: '对象类型', dataIndex: 'targetType', width: 110 },
  { title: '对象名称', key: 'targetName' },
  { title: '详情', key: 'detail' }
];

async function loadUsers() {
  const { data } = await http.get('/admin/users', { params: { keyword: userKeyword.value || undefined } });
  users.value = data.items;
}

async function loadRolesAndPerms() {
  const [r, p] = await Promise.all([http.get('/admin/roles'), http.get('/admin/permissions')]);
  roles.value = r.data;
  permissions.value = p.data;
}

async function loadMetadata() {
  const { data } = await http.get('/admin/diagrams/metadata', { params: { keyword: metaKeyword.value || undefined } });
  metadataList.value = data.items;
}

async function loadLogs() {
  const { data } = await http.get('/admin/logs', {
    params: {
      operatorName: logQuery.operatorName || undefined,
      targetType: logQuery.targetType || undefined,
      from: logDateRange.value?.[0] ? logDateRange.value[0].startOf('day').toISOString() : undefined,
      to: logDateRange.value?.[1] ? logDateRange.value[1].endOf('day').toISOString() : undefined
    }
  });
  logs.value = data.items;
}

function resetLogs() {
  logQuery.operatorName = '';
  logQuery.targetType = undefined;
  logDateRange.value = null;
  loadLogs();
}

function onTabChange(key: string) {
  if (key === 'users') loadUsers();
  else if (key === 'roles') loadRolesAndPerms();
  else if (key === 'metadata') loadMetadata();
  else if (key === 'logs') loadLogs();
}

// 新增用户
const createUserOpen = ref(false);
const newUser = reactive({ userName: '', displayName: '', password: '' });
async function submitCreateUser() {
  await http.post('/admin/users', newUser);
  message.success('用户已创建');
  createUserOpen.value = false;
  newUser.userName = '';
  newUser.displayName = '';
  newUser.password = '';
  loadUsers();
}

async function toggleUser(record: any) {
  await http.put(`/admin/users/${record.id}/status`, { enabled: !record.enabled });
  message.success(record.enabled ? '已停用该用户' : '已启用该用户');
  loadUsers();
}

function openResetPwd(record: any) {
  let pwd = '';
  Modal.confirm({
    title: `重置“${record.userName}”的密码`,
    content: '确认后将密码重置为默认密码 Reset@123（建议用户登录后尽快修改）。',
    async onOk() {
      pwd = 'Reset@123';
      await http.put(`/admin/users/${record.id}/reset-password`, { newPassword: pwd });
      message.success('密码已重置为 Reset@123');
    }
  });
}

// 授角色
const assignRoleOpen = ref(false);
const editingUser = ref<any>(null);
const selectedRoleIds = ref<string[]>([]);
async function openAssignRoles(record: any) {
  if (roles.value.length === 0) await loadRolesAndPerms();
  editingUser.value = record;
  selectedRoleIds.value = roles.value.filter((r) => record.roles.includes(r.name)).map((r) => r.id);
  assignRoleOpen.value = true;
}
async function submitAssignRoles() {
  await http.put(`/admin/users/${editingUser.value.id}/roles`, { roleIds: selectedRoleIds.value });
  message.success('用户角色已更新');
  assignRoleOpen.value = false;
  loadUsers();
}

// 角色授权
const rolePermOpen = ref(false);
const editingRole = ref<any>(null);
const selectedPermIds = ref<string[]>([]);
function openRolePerms(record: any) {
  editingRole.value = record;
  selectedPermIds.value = permissions.value
    .filter((p) => record.permissionCodes.includes(p.code))
    .map((p) => p.id);
  rolePermOpen.value = true;
}
async function submitRolePerms() {
  await http.put(`/admin/roles/${editingRole.value.id}/permissions`, { permissionIds: selectedPermIds.value });
  message.success('角色权限已更新');
  rolePermOpen.value = false;
  loadRolesAndPerms();
}

onMounted(() => {
  loadUsers();
  loadRolesAndPerms();
});
</script>
