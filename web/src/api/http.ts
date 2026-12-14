import axios from 'axios';
import { message } from 'ant-design-vue';

export const TOKEN_KEY = 'flow_atelier_token';

export const http = axios.create({
  baseURL: '/api',
  timeout: 20000
});

http.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY);
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

http.interceptors.response.use(
  (res) => res,
  (err) => {
    const status = err?.response?.status;
    const data = err?.response?.data;

    // 并发保存冲突（409 VERSION_CONFLICT）交给编辑器弹窗自行处理，不弹全局错误
    if (status === 409 && data?.code === 'VERSION_CONFLICT') {
      return Promise.reject(err);
    }

    if (status === 401 && !window.location.pathname.startsWith('/s/')) {
      localStorage.removeItem(TOKEN_KEY);
      if (window.location.pathname !== '/login') {
        window.location.href = '/login';
      }
    }

    const msg = data?.message || '操作失败，请稍后重试。';
    message.error(msg);
    return Promise.reject(err);
  }
);
