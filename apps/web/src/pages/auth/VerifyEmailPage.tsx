import { useState } from 'react'
import { Link, Navigate, useLocation } from 'react-router'
import { ApiError } from '../../lib/api'
import { authApi } from '../../lib/auth'
import { useSession } from '../../lib/session'
import styles from './Auth.module.css'
import { AuthLayout } from './AuthLayout'
import { CodeForm } from './CodeForm'
import { nextResend, useFlow } from './flow'
import { useForm } from './useForm'

export function VerifyEmailPage() {
  const { setUser } = useSession()
  const { pending: account, setPending } = useFlow()
  const { state } = useLocation()
  const form = useForm()
  const [rejected, setRejected] = useState<string>()

  // Tải lại trang thì mất mật khẩu vừa nhập. Đăng nhập lại sẽ nhận mã mới và quay về đây.
  if (!account) return <Navigate to="/login" replace state={state} />
  const { email, password } = account

  async function verify(code: string) {
    setRejected(undefined)
    await form.run(async () => {
      try {
        setUser((await authApi.verifyEmail(email, code, password)).user)
      } catch (error) {
        if (!(error instanceof ApiError) || error.code !== 'invalid_code') throw error
        setRejected(error.message)
      }
    })
  }

  // Backend không có API gửi lại riêng: đăng nhập khi chưa xác thực thì được gửi mã mới.
  async function resend() {
    let notice: string | undefined
    await form.run(async () => {
      try {
        setUser((await authApi.login(email, password)).user)
      } catch (error) {
        if (!(error instanceof ApiError) || error.code !== 'email_not_verified') throw error
        notice = error.message
        setPending({ email, password, resendAt: nextResend() })
      }
    })
    return notice
  }

  return (
    <AuthLayout
      title="Xác thực email"
      description="Nhập mã vừa gửi để kích hoạt tài khoản."
      failure={form.failure}
      footer={
        <>
          Sai email?{' '}
          <Link to="/register" state={state} className={styles.link}>
            Đăng ký lại
          </Link>
        </>
      }
    >
      <CodeForm
        email={email}
        submitLabel="Xác thực"
        pending={form.pending}
        rejected={rejected}
        resendAt={account.resendAt}
        onSubmit={(code) => void verify(code)}
        onResend={resend}
      />
    </AuthLayout>
  )
}
