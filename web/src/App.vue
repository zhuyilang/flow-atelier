<template>
  <a-config-provider :theme="warmAtelierTheme" :locale="zhCN">
    <router-view />
  </a-config-provider>
</template>

<script setup lang="ts">
import zhCN from 'ant-design-vue/es/locale/zh_CN';
import { warmAtelierTheme } from './theme';
</script>
