import { useEffect, useState } from 'react'
import type { HistoryItem } from '../../components/blocks/ScanHistory'
import type { PageSize } from '../../components/ui/PageSizeSelect'
import { ApiError } from '../../lib/api'
import { guestScans } from '../../lib/guestScans'
import { scanRun } from '../../lib/scanRun'
import { scansApi } from '../../lib/scans'
import { useSession } from '../../lib/session'
import { formatTime } from '../../lib/format'

/** Một dòng lịch sử, kèm thời gian gốc để hộp chi tiết hiện đầy đủ hơn. */
export type ScanEntry = HistoryItem & { createdAt: string }

const states = { processing: 'scanning', done: 'done', failed: 'failed' } as const

function toEntry(id: string, name: string, createdAt: string, state: ScanEntry['state']): ScanEntry {
  return { id, name, createdAt, state, time: formatTime(createdAt) }
}

type Loaded = { key: string; items: ScanEntry[]; total: number } | { key: string; items?: undefined }

function useAccountScans(enabled: boolean, page: number, pageSize: PageSize, version: string) {
  const { refresh } = useSession()
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<Loaded>()
  const key = `${page}/${pageSize}/${attempt}`

  useEffect(() => {
    if (!enabled) return
    let ignore = false
    scansApi.list(page, pageSize).then(
      ({ items, total }) => {
        if (ignore) return
        setLoaded({
          key,
          total,
          items: items.map((scan) =>
            toEntry(scan.scan_id, scan.name, scan.created_at, states[scan.status]),
          ),
        })
      },
      (error: unknown) => {
        if (ignore) return
        // Phiên hết hạn: hỏi lại để trang chuyển về chế độ khách.
        if (error instanceof ApiError && error.code === 'unauthorized') void refresh()
        else setLoaded({ key })
      },
    )
    return () => {
      ignore = true
    }
  }, [enabled, page, pageSize, version, key, refresh])

  return { loaded: loaded?.key === key ? loaded : undefined, retry: () => setAttempt(attempt + 1) }
}

/** Lịch sử của tài khoản hoặc của khách, gộp thêm lượt đang chạy ở đầu trang 1. */
export function useScanList(page: number, pageSize: PageSize) {
  const { status: sessionStatus, user, refresh } = useSession()
  const run = scanRun.useCurrent()
  const guests = guestScans.useAll()
  const ownRun = run?.owner === (user?.id ?? null) ? run : null
  const version = `${ownRun?.startedAt}/${ownRun?.phase === 'done' || ownRun?.phase === 'failed'}`
  const account = useAccountScans(Boolean(user), page, pageSize, version)

  let status: 'loading' | 'error' | 'ready' = 'ready'
  let items: ScanEntry[] = []
  let total = 0

  if (sessionStatus !== 'ready') {
    status = sessionStatus
  } else if (!user) {
    const from = pageSize === 'all' ? 0 : (page - 1) * pageSize
    const to = pageSize === 'all' ? undefined : from + pageSize
    total = guests.length
    items = guests
      .slice(from, to)
      .map((scan) => toEntry(scan.id, scan.name, scan.createdAt, scan.state))
  } else if (!account.loaded) {
    status = 'loading'
  } else if (!account.loaded.items) {
    status = 'error'
  } else {
    items = account.loaded.items
    total = account.loaded.total
  }

  const running = ownRun && ownRun.phase !== 'done' && ownRun.phase !== 'failed'
  if (status === 'ready' && running) {
    const saved = items.some((item) => item.id === ownRun.scanId)
    if (!saved) total++
    items = items.filter((item) => item.id !== ownRun.scanId)
    if (page === 1) {
      items = [toEntry(ownRun.scanId ?? 'run', ownRun.name, ownRun.startedAt, 'scanning'), ...items]
    }
  }

  const retry = sessionStatus === 'error' ? () => void refresh() : account.retry
  return { status, items, total, retry, run: ownRun }
}
