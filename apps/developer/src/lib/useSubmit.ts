import { useState } from 'react'
import { ApiError } from './api'

/** Chạy một thao tác gửi lên máy chủ, giữ trạng thái đang gửi và câu báo lỗi. */
export function useSubmit() {
  const [pending, setPending] = useState(false)
  const [error, setError] = useState<string>()

  async function submit(action: () => Promise<void>) {
    setPending(true)
    setError(undefined)
    try {
      await action()
    } catch (cause) {
      if (!(cause instanceof ApiError)) throw cause
      setError(cause.message)
    } finally {
      setPending(false)
    }
  }

  return { pending, error, submit }
}
