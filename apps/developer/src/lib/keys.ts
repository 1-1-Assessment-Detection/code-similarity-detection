import { ApiError, request } from './api'

export type ApiKey = {
  id: string
  name: string
  /** Mã theo dõi. */
  public_id: string
  /** Khóa đã che, không bao giờ là khóa đầy đủ. */
  masked_key: string
  created_at: string
  last_used_at: string | null
}

type Project = { id: string; name: string }

// Backend bắt khóa phải thuộc một dự án, còn thiết kế không có chỗ chọn, nên luôn dùng dự án này.
const projectName = 'Nhóm 1.2'

export const keysApi = {
  /** Các khóa còn hiệu lực, mới nhất trước. */
  list: () => request<ApiKey[]>('GET', 'portal/keys'),

  /** `secret` là khóa đầy đủ, backend chỉ trả về đúng một lần này. */
  async create(name: string) {
    const projects = await request<Project[]>('GET', 'portal/projects')
    const project = projects.find((item) => item.name === projectName) ?? projects[0]
    if (!project) throw new ApiError('Chưa có dự án nào để gắn khóa.')
    return request<{ key: ApiKey; secret: string }>('POST', 'portal/keys', {
      name,
      project_id: project.id,
    })
  },

  rename: (id: string, name: string) => request<ApiKey>('PATCH', `portal/keys/${id}`, { name }),

  revoke: (id: string) => request<undefined>('DELETE', `portal/keys/${id}`),
}
