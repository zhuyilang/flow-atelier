import { reactive } from 'vue';
import { http, TOKEN_KEY } from '../api/http';

export interface UserInfo {
  id: string;
  userName: string;
  displayName: string;
  enabled: boolean;
  roles: string[];
  createdAt: string;
  updatedAt: string;
}

interface AuthState {
  token: string | null;
  user: UserInfo | null;
  permissions: string[];
  loaded: boolean;
}

export const authStore = reactive<AuthState>({
  token: localStorage.getItem(TOKEN_KEY),
  user: null,
  permissions: [],
  loaded: false
});

export function hasPermission(code: string): boolean {
  return authStore.permissions.includes(code);
}

export function isAdmin(): boolean {
  return hasPermission('admin.user_manage') || hasPermission('admin.metadata_view') || hasPermission('admin.log_view');
}

export async function login(userName: string, password: string): Promise<void> {
  const { data } = await http.post('/auth/login', { userName, password });
  authStore.token = data.token;
  authStore.user = data.user;
  authStore.permissions = data.permissions ?? [];
  authStore.loaded = true;
  localStorage.setItem(TOKEN_KEY, data.token);
}

export async function fetchMe(): Promise<boolean> {
  if (!authStore.token) {
    authStore.loaded = true;
    return false;
  }
  try {
    const { data } = await http.get('/auth/me');
    authStore.user = data.user;
    authStore.permissions = data.permissions ?? [];
    authStore.loaded = true;
    return true;
  } catch {
    authStore.token = null;
    authStore.user = null;
    authStore.permissions = [];
    authStore.loaded = true;
    localStorage.removeItem(TOKEN_KEY);
    return false;
  }
}

export async function logout(): Promise<void> {
  try {
    await http.post('/auth/logout');
  } finally {
    authStore.token = null;
    authStore.user = null;
    authStore.permissions = [];
    localStorage.removeItem(TOKEN_KEY);
  }
}
