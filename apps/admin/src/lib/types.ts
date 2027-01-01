export type Role = 'user' | 'developer' | 'admin'

export const roleLabels: Record<Role, string> = {
  user: 'Người dùng',
  developer: 'Nhà phát triển',
  admin: 'Quản trị',
}

export type SignInMethod = 'google' | 'email' | 'both'

export const signInLabels: Record<SignInMethod, string> = {
  google: 'Google',
  email: 'Email',
  both: 'Google và email',
}

export type AccountKey = {
  id: string
  name: string
  /** Quản trị viên chỉ thấy khóa đã che, không bao giờ thấy khóa thật. */
  maskedKey: string
  createdAt: string
  lastUsedAt: string | null
}

export type Account = {
  id: string
  name: string
  email: string
  role: Role
  signIn: SignInMethod
  emailVerified: boolean
  suspended: boolean
  scanCount: number
  lastScanAt: string | null
  createdAt: string
  keys: AccountKey[]
}

export type AccountStatus = 'active' | 'suspended' | 'unverified'

export function accountStatus({ suspended, emailVerified }: Account): AccountStatus {
  if (suspended) return 'suspended'
  return emailVerified ? 'active' : 'unverified'
}

export type Deployment = {
  id: string
  service: string
  status: 'running' | 'replaced' | 'failed'
  message: string
  /** Không có khi service chạy từ image dựng sẵn. */
  commit: string | null
  branch: string | null
  at: string
}

export type Service = {
  name: string
  domain: string
  source: { type: 'repo'; path: string; branch: string } | { type: 'image'; image: string }
  status: 'running' | 'restarting' | 'stopped'
  cpu: number
  cpuLimit: number
  memoryMb: number
  memoryLimitMb: number
  /** Số liệu trong 1 giờ qua. */
  requests: number
  errors: number
  /** 95% yêu cầu xong trong bấy nhiêu mili giây. Không có khi chưa có yêu cầu nào. */
  p95Ms: number | null
}

export type HttpLog = {
  id: string
  at: string
  status: number
  method: string
  path: string
  durationMs: number
}

export type Container = {
  name: string
  image: string
  status: 'running' | 'restarting' | 'stopped'
  /** "14 giờ", không có khi container đã dừng. */
  uptime: string | null
  stoppedAt: string | null
  /** Phần trăm CPU của cả máy. */
  cpuPercent: number
  memoryMb: number
  memoryLimitMb: number
  receivedMb: number
  sentMb: number
}

export type ResourcePart = {
  label: string
  value: number
  color: 'api' | 'db' | 'images' | 'containers' | 'system'
}

export type Resource = {
  name: string
  unit: 'vCPU' | 'GB'
  total: number
  /** Số chữ số sau dấu phẩy khi hiện con số. */
  digits: number
  parts: ResourcePart[]
}

export type Server = { resources: Resource[]; containers: Container[] }

export type LogLevel = 'info' | 'warning' | 'error'

export type ContainerLog = {
  id: string
  at: string
  level: LogLevel
  message: string
  source: string
  /** Tên đầy đủ do Docker đặt, ví dụ "deploy-api-1". */
  container: string
  stackTrace?: string
}

/** Dùng từ 90% trở lên thì báo sắp hết. */
export const isNearLimit = (used: number, limit: number) => used / limit >= 0.9
