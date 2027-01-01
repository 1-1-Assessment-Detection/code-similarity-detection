import { useRef, useState } from 'react'
import { ApiError } from './api'
import { scansApi } from './scans'

function saveFile(file: Blob, name: string) {
  const url = URL.createObjectURL(file)
  const link = document.createElement('a')
  link.href = url
  link.download = name
  link.click()
  URL.revokeObjectURL(url)
}

/** Tải lại tệp ZIP gốc của một lượt quét, dùng chung cho mọi nút tải. */
export function useZipDownload() {
  const [downloading, setDownloading] = useState(false)
  const [failure, setFailure] = useState('')
  // Chặn lần bấm thứ hai đến trước khi nút kịp khóa.
  const busy = useRef(false)

  /** Trả về false khi lỗi, lúc đó `failure` là lời báo cho người dùng. */
  async function download(scanId: string, name: string) {
    if (busy.current) return true
    busy.current = true
    setDownloading(true)
    try {
      saveFile(await scansApi.zip(scanId), `${name}.zip`)
      return true
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      setFailure(error.message)
      return false
    } finally {
      busy.current = false
      setDownloading(false)
    }
  }

  return { downloading, failure, download }
}
