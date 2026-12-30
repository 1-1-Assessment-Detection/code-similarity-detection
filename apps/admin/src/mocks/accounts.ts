import type { Account, AccountKey } from '../lib/types'

/** Người đang mở trang quản trị. */
export const currentUser = { name: 'Trần Thu Lan', email: 'lan.tt@example.com' }

const day = (date: string) => `${date}T09:00:00+07:00`

function key(id: string, name: string, maskedKey: string, created: string, lastUsed?: string): AccountKey {
  return {
    id,
    name,
    maskedKey,
    createdAt: day(created),
    lastUsedAt: lastUsed ? day(lastUsed) : null,
  }
}

const base = {
  role: 'user' as const,
  emailVerified: true,
  suspended: false,
  keys: [] as AccountKey[],
}

// Danh sách lấy từ màn 7.1. Khóa của Lan, Nam và giờ quét gần nhất (trừ Đức) là số liệu đặt thêm.
export const accounts: Account[] = [
  {
    ...base,
    id: 'lan-tt',
    name: 'Trần Thu Lan',
    email: 'lan.tt@example.com',
    role: 'admin',
    signIn: 'google',
    scanCount: 46,
    lastScanAt: '2026-12-30T10:05:00+07:00',
    createdAt: day('2026-12-02'),
    keys: [
      key('k1', 'nhom-1-2', 'csd-7a02••••e51d', '2026-12-04', '2026-12-30'),
      key('k2', 'kiem-thu', 'csd-c3f8••••09b7', '2026-12-10', '2026-12-21'),
      key('k3', 'du-phong', 'csd-1d96••••a4c2', '2026-12-15'),
    ],
  },
  {
    ...base,
    id: 'duc-pm',
    name: 'Phạm Minh Đức',
    email: 'duc.pm@example.com',
    role: 'developer',
    signIn: 'google',
    scanCount: 12,
    lastScanAt: '2026-12-27T09:42:00+07:00',
    createdAt: day('2026-12-05'),
    keys: [
      key('k4', 'do-an-nhom-3', 'csd-4b1e••••7c20', '2026-12-20', '2026-12-29'),
      key('k5', 'thu-nghiem', 'csd-90fd••••2ab6', '2026-12-08'),
    ],
  },
  {
    ...base,
    id: 'nam-nh',
    name: 'Nguyễn Hoàng Nam',
    email: 'nam.nh@example.com',
    role: 'developer',
    signIn: 'google',
    scanCount: 4,
    lastScanAt: '2026-12-22T14:10:00+07:00',
    createdAt: day('2026-12-08'),
    keys: [key('k6', 'bai-tap-lon', 'csd-58ce••••d3f1', '2026-12-12', '2026-12-22')],
  },
  {
    ...base,
    id: 'huong-lt',
    name: 'Lê Thị Hương',
    email: 'huong.lt@example.com',
    signIn: 'email',
    scanCount: 23,
    lastScanAt: '2026-12-29T15:36:00+07:00',
    createdAt: day('2026-12-11'),
  },
  {
    ...base,
    id: 'anh-hm',
    name: 'Hoàng Mai Anh',
    email: 'anh.hm@example.com',
    signIn: 'google',
    scanCount: 17,
    lastScanAt: '2026-12-28T08:20:00+07:00',
    createdAt: day('2026-12-14'),
  },
  {
    ...base,
    id: 'bao-vq',
    name: 'Vũ Quốc Bảo',
    email: 'bao.vq@example.com',
    signIn: 'both',
    scanCount: 9,
    lastScanAt: '2026-12-26T19:03:00+07:00',
    createdAt: day('2026-12-19'),
  },
  {
    ...base,
    id: 'khanh-bv',
    name: 'Bùi Văn Khánh',
    email: 'khanh.bv@example.com',
    signIn: 'email',
    suspended: true,
    scanCount: 2,
    lastScanAt: '2026-12-22T11:47:00+07:00',
    createdAt: day('2026-12-21'),
  },
  {
    ...base,
    id: 'ha-dt',
    name: 'Đặng Thu Hà',
    email: 'ha.dt@example.com',
    signIn: 'email',
    emailVerified: false,
    scanCount: 0,
    lastScanAt: null,
    createdAt: day('2026-12-29'),
  },
]
