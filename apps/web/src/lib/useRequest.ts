import { useCallback, useEffect, useState } from 'react'
import { ApiError, NO_RESPONSE } from './api'

type Result<T> = { load: () => Promise<T>; data?: T; error?: ApiError }

/**
 * Tải dữ liệu khi mở trang. `load` phải giữ nguyên giữa các lần vẽ (useCallback), đổi thì tải lại.
 * `pollDelay` trả về số mili giây để hỏi lại, hoặc undefined để dừng.
 */
export function useRequest<T>(load: () => Promise<T>, pollDelay?: (data: T) => number | undefined) {
  const [result, setResult] = useState<Result<T>>()
  const current = result?.load === load ? result : undefined

  const run = useCallback(
    () =>
      load().then(
        (data) => setResult({ load, data }),
        (error: unknown) =>
          setResult((last) =>
            // Hỏi lại mà lỗi thì giữ dữ liệu đang có.
            last?.load === load && last.data !== undefined
              ? { ...last }
              : { load, error: error instanceof ApiError ? error : new ApiError('unknown', NO_RESPONSE) },
          ),
      ),
    [load],
  )

  useEffect(() => {
    void run()
  }, [run])

  const delay = current?.data !== undefined ? pollDelay?.(current.data) : undefined
  useEffect(() => {
    if (delay === undefined) return
    const timer = setTimeout(() => void run(), delay)
    return () => clearTimeout(timer)
  }, [delay, run, current])

  return {
    data: current?.data,
    error: current?.error,
    retry() {
      setResult(undefined)
      void run()
    },
  }
}
