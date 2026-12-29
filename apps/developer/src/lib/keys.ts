import { request } from './api'

export type ApiKey = {
  id: string
  name: string
  /** Mã theo dõi. */
  public_id: string
  /** Khóa đã che, không bao giờ là khóa đầy đủ. */
  masked_key: string
  created_at: string
  last_used_at: string | null
  /** Khác null = đã thu hồi. */
  revoked_at: string | null
}

export const keysApi = {
  /** Các khóa còn hiệu lực của tài khoản đang đăng nhập, mới nhất trước. */
  list: () => request<ApiKey[]>('GET', 'portal/keys'),

  /** Kèm cả khóa đã thu hồi, mới nhất trước. */
  listAll: () => request<ApiKey[]>('GET', 'portal/keys?include_revoked=true'),

  /** `secret` là khóa đầy đủ, backend chỉ trả về đúng một lần này. */
  create: (name: string) => request<{ key: ApiKey; secret: string }>('POST', 'portal/keys', { name }),

  rename: (id: string, name: string) => request<ApiKey>('PATCH', `portal/keys/${id}`, { name }),

  revoke: (id: string) => request<undefined>('DELETE', `portal/keys/${id}`),
}
