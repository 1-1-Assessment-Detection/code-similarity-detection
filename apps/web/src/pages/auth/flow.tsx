import { createContext, use, useState } from 'react'
import { Outlet } from 'react-router'

const RESEND_WAIT = 60_000 // backend bỏ qua yêu cầu gửi lại trong 60 giây

export const nextResend = () => Date.now() + RESEND_WAIT

type Pending = { email: string; password: string; resendAt: number }
type Reset = {
  email: string
  resendAt: number
  code?: string
  /** Backend từ chối mã, cần nhập lại. */
  rejected?: string
  done?: boolean
}

type Flow = {
  /** Tài khoản đang chờ xác thực email. */
  pending?: Pending
  setPending: (pending: Pending) => void
  /** Lần đặt lại mật khẩu đang làm. */
  reset?: Reset
  setReset: (reset: Reset) => void
}

const FlowContext = createContext<Flow | null>(null)

export function useFlow() {
  const flow = use(FlowContext)
  if (!flow) throw new Error('useFlow phải nằm trong FlowLayout')
  return flow
}

/** Giữ dữ liệu giữa các bước. Chỉ nằm trong bộ nhớ vì có mật khẩu, tải lại trang là mất. */
export function FlowLayout() {
  const [pending, setPending] = useState<Pending>()
  const [reset, setReset] = useState<Reset>()
  return (
    <FlowContext value={{ pending, setPending, reset, setReset }}>
      <Outlet />
    </FlowContext>
  )
}
