import { useEffect, useState } from 'react'
import { getScan, REVIEW_THRESHOLD, type ScanResult } from './api'

const POLL_MS = 3000

// Tải kết quả quét; còn cặp chờ AI thì tự tải lại cho đến khi xong
export default function useScan(scanId: string) {
  const [scan, setScan] = useState<ScanResult | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let stopped = false
    let waiting = false
    let timer: number | undefined
    const load = () => getScan(scanId, REVIEW_THRESHOLD)
      .then((r) => {
        if (stopped) return
        setScan(r)
        setError('')
        waiting = r.ai_pending > 0
        if (waiting) timer = window.setTimeout(load, POLL_MS)
      })
      .catch((e: Error) => {
        if (stopped) return
        setError(e.message)
        // Lỗi mạng thoáng qua khi đang chờ AI thì thử lại
        if (waiting) timer = window.setTimeout(load, POLL_MS)
      })
    load()
    return () => {
      stopped = true
      window.clearTimeout(timer)
    }
  }, [scanId])

  return { scan, error }
}
