import type { Deployment, HttpLog, Service } from '../lib/types'

/** Lúc số liệu mẫu được chụp lại, cũng là mốc để lọc log theo thời gian. */
export const snapshotAt = '2026-12-30T12:18:00+07:00'

const running = { status: 'running', cpu: 0, cpuLimit: 20, memoryLimitMb: 1024, errors: 0 } as const

// Lấy từ màn 8.1 và 8.2. Thời gian phản hồi của 9router là số đặt thêm.
export const services: Service[] = [
  {
    ...running,
    name: 'web',
    domain: 'app.codesimilardetect.id.vn',
    source: { type: 'repo', path: '/apps/web', branch: 'main' },
    memoryMb: 19,
    requests: 12,
    p95Ms: 184,
  },
  {
    ...running,
    name: 'developer',
    domain: 'developer.codesimilardetect.id.vn',
    source: { type: 'repo', path: '/apps/developer', branch: 'main' },
    memoryMb: 14,
    requests: 0,
    p95Ms: null,
  },
  {
    ...running,
    name: '9router',
    domain: '9router.codesimilardetect.id.vn',
    source: { type: 'image', image: 'decolua/9router' },
    memoryMb: 194,
    requests: 192,
    p95Ms: 640,
  },
]

const fixMessage = 'fix(developer): Nối trang nhà phát triển với backend khi triển khai (#79)'
const featMessage = 'feat: Giao diện mới, trang nhà phát triển và AI chấm song song (#78)'

const image = { service: '9router', message: 'Image decolua/9router', commit: null, branch: null }

/** Mới nhất đứng trước. */
export const deployments: Deployment[] = [
  { ...image, id: 'd1', status: 'running', at: '2026-12-30T11:09:00+07:00' },
  { ...image, id: 'd2', status: 'replaced', at: '2026-12-30T11:08:00+07:00' },
  {
    id: 'd3',
    service: 'web',
    status: 'running',
    message: fixMessage,
    commit: '33cf9d3',
    branch: 'main',
    at: '2026-12-29T16:53:00+07:00',
  },
  {
    id: 'd4',
    service: 'developer',
    status: 'running',
    message: fixMessage,
    commit: '33cf9d3',
    branch: 'main',
    at: '2026-12-29T16:53:00+07:00',
  },
  ...['16:42', '16:37', '16:29'].map((time) => ({
    id: `web-${time}`,
    service: 'web',
    status: 'replaced' as const,
    message: featMessage,
    commit: '8ca480b',
    branch: 'main',
    at: `2026-12-29T${time}:00+07:00`,
  })),
]

const webLogs: [time: string, status: number, request: string, durationMs: number][] = [
  ['11:26:57', 200, 'GET /robots.txt', 2],
  ['11:58:33', 200, 'GET /login', 4],
  ['11:58:35', 200, 'POST /api/v1/auth/google', 184],
  ['12:04:18', 200, 'GET /', 4],
  ['12:04:18', 304, 'GET /assets/index.js', 1],
  ['12:09:52', 200, 'GET /favicon.svg', 2],
  ['12:15:07', 200, 'GET /results/scan_2026_031', 4],
  ['12:15:08', 200, 'GET /api/v1/similarity/scans/scan_2026_031', 61],
  ['12:16:40', 200, 'GET /', 4],
  ['12:16:40', 200, 'GET /assets/index.css', 3],
  ['12:16:41', 200, 'GET /assets/index.js', 8],
  ['12:16:41', 200, 'GET /api/v1/auth/me', 22],
]

/** Thiết kế chỉ có log của web, các service khác để trống. */
export const httpLogs: Record<string, HttpLog[]> = {
  web: webLogs.map(([time, status, request, durationMs], index) => {
    const [method = '', path = ''] = request.split(' ')
    return { id: String(index), at: `2026-12-30T${time}+07:00`, status, method, path, durationMs }
  }),
}
