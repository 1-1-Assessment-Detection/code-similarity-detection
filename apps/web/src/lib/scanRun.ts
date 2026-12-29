import { ApiError } from './api'
import { guestScans } from './guestScans'
import { scansApi, type Scan } from './scans'
import { createStore } from './store'

export type ScanRun = {
  /** Người quét. null là khách. */
  owner: string | null
  name: string
  fileName: string
  fileSize: number
  startedAt: string
  submissions: number
  phase: 'uploading' | 'scanning' | 'reviewing' | 'done' | 'failed'
  scanId?: string
  /** Lỗi do chính tệp thì phải chọn tệp khác, còn lại thì thử lại được. */
  error?: { title: string; description: string; badFile: boolean }
}

type StartOptions = { file: File; name: string; submissions: number; owner: string | null }

const POLL_DELAY = 3000
// AI kẹt thì thôi chờ, kết quả của thuật toán đã xem được.
const MAX_POLLS = 100

const store = createStore<ScanRun | null>(null)

// Mỗi lượt quét giữ một mã, để lượt cũ không ghi đè lên lượt mới.
let current = 0

function toFailure(error: unknown): NonNullable<ScanRun['error']> {
  const code = error instanceof ApiError ? error.code : 'unknown'
  if (code === 'no_response') {
    return {
      title: 'Không gửi được tệp',
      description: 'Kiểm tra kết nối mạng rồi thử lại. Tên và ngôn ngữ vẫn được giữ.',
      badFile: false,
    }
  }
  if (error instanceof ApiError && (code === 'bad_request' || code === 'payload_too_large')) {
    return { title: 'Tệp ZIP chưa dùng được', description: error.message, badFile: true }
  }
  return {
    title: 'Quét không thành công',
    description: 'Máy chủ gặp lỗi khi xử lý bài nộp. Tên và ngôn ngữ vẫn được giữ.',
    badFile: false,
  }
}

async function waitForAi(scan: Scan, isCurrent: () => boolean) {
  let pending = scan.ai_pending
  for (let poll = 0; pending > 0 && poll < MAX_POLLS && isCurrent(); poll++) {
    await new Promise((resolve) => setTimeout(resolve, POLL_DELAY))
    try {
      pending = (await scansApi.get(scan.scan_id)).ai_pending
    } catch {
      // Mất mạng thoáng qua thì hỏi lại ở lần sau.
    }
  }
}

export const scanRun = {
  useCurrent: store.useValue,

  clear() {
    current++
    store.set(null)
  },

  async start({ file, name, submissions, owner }: StartOptions) {
    const id = ++current
    const isCurrent = () => id === current
    const startedAt = new Date().toISOString()
    const update = (change: Partial<ScanRun>) => {
      const run = store.get()
      if (isCurrent() && run) store.set({ ...run, ...change })
    }

    store.set({
      owner,
      name,
      fileName: file.name,
      fileSize: file.size,
      startedAt,
      submissions,
      phase: 'uploading',
    })

    try {
      const scan = await scansApi.create(file, name, () => update({ phase: 'scanning' }))
      if (!owner) {
        guestScans.add({ id: scan.scan_id, name: scan.name, createdAt: scan.created_at, state: 'done' })
      }
      update({
        phase: 'reviewing',
        scanId: scan.scan_id,
        name: scan.name,
        submissions: scan.submission_count,
      })
      await waitForAi(scan, isCurrent)
      update({ phase: 'done' })
    } catch (error) {
      const failure = toFailure(error)
      if (!owner && error instanceof ApiError && error.code === 'internal_error') {
        guestScans.add({ id: `failed_${startedAt}`, name, createdAt: startedAt, state: 'failed' })
      }
      update({ phase: 'failed', error: failure })
    }
  },
}
