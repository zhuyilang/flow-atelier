<template>
  <div class="login-page">
    <div class="login-card atelier-card">
      <div class="brand-header">
        <div class="brand-logo atelier-serif">Atelier Flow</div>
        <div class="brand-sub">在线流程图管理系统 · 温润纸感工作台</div>
      </div>

      <a-form :model="form" layout="vertical" @finish="handleSubmit">
        <a-form-item
          label="用户名"
          name="userName"
          :rules="[{ required: true, message: '请输入用户名' }]"
        >
          <a-input v-model:value="form.userName" placeholder="例如：alice / bob / admin" size="large" />
        </a-form-item>

        <a-form-item
          label="密码"
          name="password"
          :rules="[{ required: true, message: '请输入密码' }]"
        >
          <a-input-password v-model:value="form.password" placeholder="请输入登录密码" size="large" />
        </a-form-item>

        <a-button type="primary" html-type="submit" block size="large" :loading="loading">
          登录进入工作台
        </a-button>
      </a-form>

      <div class="login-footer">
        封闭式个人流程图系统 · 默认私有存储，仅限授权与分享链接访问
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { message } from 'ant-design-vue';
import { login } from '../stores/auth';

const router = useRouter();
const route = useRoute();
const loading = ref(false);
const form = reactive({ userName: '', password: '' });

async function handleSubmit() {
  loading.value = true;
  try {
    await login(form.userName, form.password);
    message.success('登录成功');
    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/diagrams';
    router.replace(redirect);
  } finally {
    loading.value = false;
  }
}
</script>

<style scoped>
.login-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  background: radial-gradient(circle at 20% 10%, #FBF0EB 0%, #F8F5F0 55%, #F0EAE0 100%);
}
.login-card {
  width: 400px;
  padding: 34px 32px 26px;
  box-shadow: 0 14px 36px rgba(38, 33, 27, 0.08);
}
.brand-header {
  text-align: center;
  margin-bottom: 24px;
}
.brand-logo {
  font-size: 26px;
  font-weight: 700;
  color: var(--text-primary);
}
.brand-sub {
  font-size: 12.5px;
  color: var(--text-muted);
  margin-top: 4px;
}
.login-footer {
  margin-top: 20px;
  padding-top: 14px;
  border-top: 1px solid var(--border);
  text-align: center;
  font-size: 12px;
  color: var(--text-muted);
}
</style>
