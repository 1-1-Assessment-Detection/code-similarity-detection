// Dữ liệu giả cho khu vực API — thay bằng dữ liệu thật khi backend có API quản lý khóa
export type ApiKey = {
  id: string // mã theo dõi (rút gọn)
  name: string
  masked: string
  createdAt: string
  lastUsedAt: string | null
  revoked?: boolean
}

export const account = 'dev@example.com'

export const initialKeys: ApiKey[] = [
  { id: '05c55d20…7e858e93', name: 'nhom-1.2-production', masked: 'csd-7f3a•••••9c2e', createdAt: '2026-12-15', lastUsedAt: '2026-12-23' },
  { id: 'ce07d83c…6e3edfef', name: 'nhom-1.2-test', masked: 'csd-c41b•••••0561', createdAt: '2026-12-12', lastUsedAt: '2026-12-23' },
  { id: '786cb4d9…5e63810b', name: 'demo-noi-bo', masked: 'csd-2b65•••••0dce', createdAt: '2026-11-30', lastUsedAt: null },
]

export type Usage = {
  hours: Record<number, [requests: number, posts: number]>
  submissions: number
  tokens: number
  postErrors: number
  getErrors: number
}

const production = initialKeys[0].id
const test = initialKeys[1].id

export const periods = ['Hôm nay', 'Hôm qua'] as const
export type Period = (typeof periods)[number]

export const usage: Record<Period, Record<string, Usage>> = {
  'Hôm nay': {
    [production]: {
      hours: { 2: [18, 1], 3: [22, 2], 8: [14, 1], 9: [20, 2], 10: [26, 2], 11: [12, 1], 13: [16, 1], 14: [24, 3], 15: [10, 1] },
      submissions: 390, tokens: 77310, postErrors: 1, getErrors: 1,
    },
    [test]: {
      hours: { 2: [6, 1], 3: [4, 0], 9: [8, 1], 10: [6, 1], 13: [4, 0], 14: [10, 1] },
      submissions: 96, tokens: 19110, postErrors: 0, getErrors: 1,
    },
  },
  'Hôm qua': {
    [production]: {
      hours: { 8: [12, 1], 9: [18, 2], 10: [22, 2], 14: [16, 1], 16: [8, 1] },
      submissions: 168, tokens: 33120, postErrors: 0, getErrors: 1,
    },
    [test]: {
      hours: { 9: [4, 0], 10: [6, 1] },
      submissions: 24, tokens: 4680, postErrors: 0, getErrors: 0,
    },
  },
}
