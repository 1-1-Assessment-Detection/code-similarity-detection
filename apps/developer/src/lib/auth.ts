import { request } from './api'

export type User = { id: string; name: string | null; email: string }

export const authApi = {
  config: () => request<{ google_client_id: string | null }>('GET', 'auth/config'),
  me: () => request<{ user: User | null }>('GET', 'auth/me'),
  google: (idToken: string) => request<unknown>('POST', 'auth/google', { id_token: idToken }),
  logout: () => request<unknown>('POST', 'auth/logout', {}),
  /** Chỉ thành công khi phiên đăng nhập bằng Google và tài khoản có quyền nhà phát triển. */
  developer: () => request<User>('GET', 'portal/me'),
}
