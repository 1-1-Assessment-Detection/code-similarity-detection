import { request } from './api'

export type User = { id: string; name: string | null; email: string }
type Session = { user: User | null }
type Message = { message: string }

export const authApi = {
  config: () => request<{ google_client_id: string | null }>('auth/config'),
  me: () => request<Session>('auth/me'),
  login: (email: string, password: string) => request<Session>('auth/login', { email, password }),
  google: (idToken: string) => request<Session>('auth/google', { id_token: idToken }),
  register: (name: string, email: string, password: string) =>
    request<Message>('auth/register', { name, email, password }),
  verifyEmail: (email: string, code: string, password: string) =>
    request<Session>('auth/verify-email', { email, code, password }),
  forgotPassword: (email: string) => request<Message>('auth/forgot-password', { email }),
  resetPassword: (email: string, code: string, newPassword: string) =>
    request<Message>('auth/reset-password', { email, code, new_password: newPassword }),
  logout: () => request<Session>('auth/logout', {}),
}
