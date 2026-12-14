<template>
  <a-modal :open="open" :title="`分享与协作 — ${diagramTitle}`" width="600px" :footer="null" @cancel="emit('update:open', false)">
    <a-alert
      type="info"
      show-icon
      style="margin-bottom:16px"
      message="默认私有（不设公开选项）。仅支持通过只读分享链接或指定协作者开放访问。"
    />

    <!-- E1 & E5: 只读分享链接 -->
    <div class="block">
      <div class="block-title">只读分享链接</div>
      <div v-if="status?.activeLink" class="link-box">
        <a-input :value="shareUrl" readonly />
        <a-button @click="copyLink">复制</a-button>
        <a-button danger @click="confirmRevoke">撤销链接</a-button>
      </div>
      <div v-if="status?.activeLink" class="link-meta">
        有效期至：{{ status.activeLink.expiresAt ? formatTime(status.activeLink.expiresAt) : '不设期限' }}
        · 累计访问：<strong>{{ status.activeLink.visitCount }}</strong> 次
      </div>
      <div class="link-create">
        <a-select v-model:value="validDays" style="width:150px">
          <a-select-option :value="7">7 天有效</a-select-option>
          <a-select-option :value="30">30 天有效</a-select-option>
          <a-select-option :value="0">不设有效期</a-select-option>
        </a-select>
        <a-button type="primary" @click="createLink">
          {{ status?.activeLink ? '重新生成链接' : '生成只读分享链接' }}
        </a-button>
      </div>
    </div>

    <a-divider />

    <!-- E3: 协作者管理 -->
    <div class="block">
      <div class="block-title">协作者授权（编辑权不含删除、分享与转交所有权）</div>
      <div class="collab-add">
        <a-input v-model:value="collabUser" placeholder="输入对方用户名（如 bob）" />
        <a-select v-model:value="collabLevel" style="width:120px">
          <a-select-option value="View">仅查看</a-select-option>
          <a-select-option value="Edit">可编辑</a-select-option>
        </a-select>
        <a-button type="primary" @click="addCollab">添加</a-button>
      </div>

      <a-list :data-source="status?.collaborators ?? []" size="small" :locale="{ emptyText: '暂无协作者' }">
        <template #renderItem="{ item }">
          <a-list-item>
            <a-list-item-meta :title="`${item.displayName} (${item.userName})`" />
            <template #actions>
              <a-select
                :value="item.accessLevel"
                size="small"
                style="width:96px"
                @change="(val: string) => changeLevel(item.userId, val)"
              >
                <a-select-option value="View">仅查看</a-select-option>
                <a-select-option value="Edit">可编辑</a-select-option>
              </a-select>
              <a-button type="link" danger size="small" @click="removeCollab(item.userId)">移除</a-button>
            </template>
          </a-list-item>
        </template>
      </a-list>
    </div>

    <a-divider />

    <!-- E4: 转交所有权 -->
    <div class="block">
      <div class="block-title">转交所有权（转交后您将降为编辑协作者，不再保留特权）</div>
      <div class="collab-add">
        <a-input v-model:value="transferTarget" placeholder="输入新所有者用户名" />
        <a-button danger @click="confirmTransfer">转交所有权</a-button>
      </div>
    </div>
  </a-modal>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { message, Modal } from 'ant-design-vue';
import { http } from '../api/http';
import { formatTime } from '../utils/format';

const props = defineProps<{ open: boolean; diagramId: string; diagramTitle: string }>();
const emit = defineEmits<{ (e: 'update:open', val: boolean): void; (e: 'changed'): void }>();

const status = ref<any>(null);
const validDays = ref<number>(7);
const collabUser = ref('');
const collabLevel = ref('Edit');
const transferTarget = ref('');

const shareUrl = computed(() =>
  status.value?.activeLink ? `${window.location.origin}/s/${status.value.activeLink.token}` : ''
);

async function load() {
  if (!props.diagramId) return;
  const { data } = await http.get(`/diagrams/${props.diagramId}/share`);
  status.value = data;
}

watch(() => props.open, (v) => { if (v) load(); });

async function createLink() {
  await http.post(`/diagrams/${props.diagramId}/share/link`, {
    validDays: validDays.value === 0 ? null : validDays.value
  });
  message.success('已生成只读分享链接');
  await load();
  emit('changed');
}

function confirmRevoke() {
  Modal.confirm({
    title: '确认撤销分享链接？',
    content: '撤销后链接将立即失效，任何持旧链接的访客都无法继续查看。',
    okText: '确认撤销',
    okType: 'danger',
    cancelText: '取消',
    async onOk() {
      await http.delete(`/diagrams/${props.diagramId}/share/link`);
      message.success('分享链接已撤销');
      await load();
      emit('changed');
    }
  });
}

async function copyLink() {
  await navigator.clipboard.writeText(shareUrl.value);
  message.success('分享链接已复制到剪贴板');
}

async function addCollab() {
  if (!collabUser.value.trim()) {
    message.warning('请输入协作者用户名');
    return;
  }
  await http.post(`/diagrams/${props.diagramId}/collaborators`, {
    userName: collabUser.value.trim(),
    accessLevel: collabLevel.value
  });
  collabUser.value = '';
  message.success('已添加协作者');
  await load();
  emit('changed');
}

async function changeLevel(userId: string, accessLevel: string) {
  await http.put(`/diagrams/${props.diagramId}/collaborators/${userId}`, { accessLevel });
  message.success('权限已更新');
  await load();
}

async function removeCollab(userId: string) {
  await http.delete(`/diagrams/${props.diagramId}/collaborators/${userId}`);
  message.success('已移除协作者');
  await load();
  emit('changed');
}

function confirmTransfer() {
  if (!transferTarget.value.trim()) {
    message.warning('请输入目标用户名');
    return;
  }
  Modal.confirm({
    title: `确认将所有权转交给“${transferTarget.value.trim()}”？`,
    content: '转交后该图将归对方所有，您将降为编辑协作者，不再拥有删除、分享与转交权限。',
    okText: '确认转交',
    okType: 'danger',
    cancelText: '取消',
    async onOk() {
      await http.post(`/diagrams/${props.diagramId}/transfer`, { targetUserName: transferTarget.value.trim() });
      message.success('所有权已转交');
      transferTarget.value = '';
      emit('update:open', false);
      emit('changed');
    }
  });
}
</script>

<style scoped>
.block { display: flex; flex-direction: column; gap: 10px; }
.block-title { font-weight: 600; font-size: 13.5px; }
.link-box, .link-create, .collab-add { display: flex; gap: 8px; }
.link-meta { font-size: 12px; color: var(--text-muted); }
</style>
