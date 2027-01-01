import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'

/**
 * Xem các trạng thái không tự xảy ra với dữ liệu mẫu, bằng đuôi địa chỉ:
 * ?mock=loading, ?mock=error, ?mock=strained (chỉ trang Máy chủ).
 */
export function useMockView() {
  const [params, setParams] = useSearchParams()
  const [reloading, setReloading] = useState(false)
  const forced = params.get('mock')

  useEffect(() => {
    if (!reloading) return
    const timer = setTimeout(() => setReloading(false), 600)
    return () => clearTimeout(timer)
  }, [reloading])

  return {
    loading: forced === 'loading' || reloading,
    failed: forced === 'error' && !reloading,
    strained: forced === 'strained',
    /** Giả lập tải lại, xong thì trở về trạng thái bình thường. */
    reload() {
      setReloading(true)
      setParams({}, { replace: true })
    },
  }
}
