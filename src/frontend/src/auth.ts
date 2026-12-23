// Gọi API đăng nhập. Phiên đăng nhập là cookie HttpOnly do backend đặt, trình duyệt tự gửi kèm.
import { request } from './api'

const BASE = '/api/v1/auth'

export interface User { id: string; name: string | null; email: string }

interface Session { user: User | null }

const post = <T>(path: string, body?: object) =>
  request<T>(`${BASE}/${path}`, {
    method: 'POST',
    headers: body && { 'Content-Type': 'application/json' },
    body: body && JSON.stringify(body),
  })

export const getSession = () => request<Session>(`${BASE}/me`)
export const getAuthConfig = () => request<{ google_client_id: string | null }>(`${BASE}/config`)

export const register = (name: string, email: string, password: string) =>
  post<{ message: string }>('register', { name, email, password })
export const verifyEmail = (email: string, code: string, password: string) => post<Session>('verify-email', { email, code, password })
export const login = (email: string, password: string) => post<Session>('login', { email, password })
export const loginGoogle = (idToken: string) => post<Session>('google', { id_token: idToken })
export const forgotPassword = (email: string) => post<{ message: string }>('forgot-password', { email })
export const resetPassword = (email: string, code: string, newPassword: string) =>
  post<{ message: string }>('reset-password', { email, code, new_password: newPassword })
export const logout = () => post<Session>('logout')
