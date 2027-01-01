import type { Container, ContainerLog, LogLevel, Resource, Server } from '../lib/types'

const cpu: Resource = {
  name: 'CPU',
  unit: 'vCPU',
  total: 2,
  digits: 2,
  parts: [
    { label: 'api', value: 0.23, color: 'api' },
    { label: 'db', value: 0.06, color: 'db' },
    { label: 'Container khác', value: 0.02, color: 'containers' },
    { label: 'Ngoài Docker', value: 0.05, color: 'system' },
  ],
}

const memory = (api: number, db: number, containers: number, system: number): Resource => ({
  name: 'RAM',
  unit: 'GB',
  total: 4,
  digits: 2,
  parts: [
    { label: 'api', value: api, color: 'api' },
    { label: 'db', value: db, color: 'db' },
    { label: 'Container khác', value: containers, color: 'containers' },
    { label: 'Ngoài Docker', value: system, color: 'system' },
  ],
})

const disk: Resource = {
  name: 'Ổ đĩa',
  unit: 'GB',
  total: 30,
  digits: 1,
  parts: [
    { label: 'Dữ liệu PostgreSQL', value: 1.8, color: 'db' },
    { label: 'Image Docker', value: 5.1, color: 'images' },
    { label: 'Ngoài Docker', value: 7.3, color: 'system' },
  ],
}

const running = { status: 'running', stoppedAt: null } as const

const api: Container = {
  ...running,
  name: 'api',
  image: '…/code-similarity-detection-api:latest',
  uptime: '14 giờ',
  cpuPercent: 11.4,
  memoryMb: 612,
  memoryLimitMb: 2048,
  receivedMb: 48,
  sentMb: 126,
}

const db: Container = {
  ...running,
  name: 'db',
  image: 'postgres:17-alpine',
  uptime: '6 ngày',
  cpuPercent: 3.1,
  memoryMb: 184,
  memoryLimitMb: 1024,
  receivedMb: 31,
  sentMb: 74,
}

const caddy: Container = {
  ...running,
  name: 'caddy',
  image: 'caddy:2-alpine',
  uptime: '6 ngày',
  cpuPercent: 0.4,
  memoryMb: 21,
  memoryLimitMb: 128,
  receivedMb: 172,
  sentMb: 180,
}

const cloudflared: Container = {
  ...running,
  name: 'cloudflared',
  image: 'cloudflare/cloudflared:2026.12.2',
  uptime: '6 ngày',
  cpuPercent: 0.3,
  memoryMb: 24,
  memoryLimitMb: 128,
  receivedMb: 66,
  sentMb: 71,
}

const watchtower: Container = {
  ...running,
  name: 'watchtower',
  image: 'nickfedor/watchtower:1.26.0',
  uptime: '6 ngày',
  cpuPercent: 0.1,
  memoryMb: 14,
  memoryLimitMb: 64,
  receivedMb: 9,
  sentMb: 2,
}

/** Màn 9.1. */
export const server: Server = {
  resources: [cpu, memory(0.6, 0.18, 0.06, 1.06), disk],
  containers: [api, db, caddy, cloudflared, watchtower],
}

/** Màn 9.4: api sắp chạm giới hạn RAM và cloudflared đã dừng. */
export const strainedServer: Server = {
  resources: [cpu, memory(1.84, 0.61, 0.03, 1.14), disk],
  containers: [
    { ...api, memoryMb: 1884 },
    { ...db, memoryMb: 625 },
    caddy,
    {
      ...cloudflared,
      status: 'stopped',
      uptime: null,
      stoppedAt: '2026-12-30T11:58:00+07:00',
      cpuPercent: 0,
      memoryMb: 0,
    },
    watchtower,
  ],
}

/** Lần cuối có số liệu, dùng khi mất kết nối (màn 9.5). */
export const lastSeenAt = '2026-12-30T12:04:00+07:00'

// Nội dung lấy từ màn 9.2, nơi ghi log lấy theo mã nguồn backend.
const apiLogs: [time: string, level: LogLevel, message: string, source: string][] = [
  ['11:21:04', 'info', 'AI đã ổn: số lượt gọi cùng lúc 7 -> 8', 'Program'],
  ['11:32:18', 'info', 'Bắt đầu lượt quét scan_2026_029 (api): 24 bài', 'ScanWorker'],
  ['11:32:20', 'info', 'Vùng xám: 9 cặp cần AI xem lại', 'AnalysisController'],
  ['11:33:02', 'info', 'Xong lượt quét scan_2026_029: 44 giây, AI chấm được 9 cặp, lỗi 0 cặp', 'ScanWorker'],
  ['11:48:02', 'info', 'Bắt đầu lượt quét scan_2026_030 (web): 36 bài', 'ScanWorker'],
  ['11:48:05', 'info', 'Vùng xám: 14 cặp cần AI xem lại', 'AnalysisController'],
  ['11:48:19', 'warning', 'AI báo bận: số lượt gọi cùng lúc 8 -> 4', 'Program'],
  ['11:48:41', 'warning', 'AI chấm lỗi cặp 5d0c91e2 của scan_2026_030: 429 Too Many Requests', 'ScanWorker'],
  ['11:49:10', 'info', 'AI đã ổn: số lượt gọi cùng lúc 4 -> 5', 'Program'],
  ['11:49:36', 'info', 'Xong lượt quét scan_2026_030: 94 giây, AI chấm được 13 cặp, lỗi 1 cặp', 'ScanWorker'],
  ['11:52:07', 'error', 'Không lưu được file zip của 8c1f40d7 lên R2', 'AnalysisController'],
  ['12:03:55', 'warning', 'ID token Google không hợp lệ: JWT has expired.', 'AuthController'],
  ['12:10:12', 'info', 'Bắt đầu lượt quét scan_2026_031 (web): 36 bài', 'ScanWorker'],
  ['12:10:15', 'info', 'Vùng xám: 11 cặp cần AI xem lại', 'AnalysisController'],
  ['12:11:20', 'info', 'Xong lượt quét scan_2026_031: 68 giây, AI chấm được 11 cặp, lỗi 0 cặp', 'ScanWorker'],
  ['12:17:46', 'info', 'Bắt đầu lượt quét scan_2026_032 (api): 18 bài', 'ScanWorker'],
  ['12:17:48', 'info', 'Vùng xám: 6 cặp cần AI xem lại', 'AnalysisController'],
]

const stackTrace = `Amazon.S3.AmazonS3Exception: Service Unavailable
 at Amazon.S3.AmazonS3Client.PutObjectAsync
 at CodeSimilarity.Api.Services.R2Storage
 at CodeSimilarity.Api.Controllers.AnalysisController`

/** Thiết kế chỉ có log của api, các container khác để trống. */
export const containerLogs: Record<string, ContainerLog[]> = {
  api: apiLogs.map(([time, level, message, source], index) => ({
    id: String(index),
    at: `2026-12-30T${time}+07:00`,
    level,
    message,
    source,
    container: 'deploy-api-1',
    stackTrace: level === 'error' ? stackTrace : undefined,
  })),
}
