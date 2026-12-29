import { useEffect, useRef } from 'react'
import { Link, Navigate, useLocation, useNavigate } from 'react-router'
import { ButtonLink } from '../../components/ui/Button'
import { Input } from '../../components/ui/Input'
import { Steps } from '../../components/ui/Steps'
import { ApiError } from '../../lib/api'
import { authApi } from '../../lib/auth'
import { useSession } from '../../lib/session'
import styles from './Auth.module.css'
import { AuthLayout } from './AuthLayout'
import { CodeForm } from './CodeForm'
import { nextResend, useFlow } from './flow'
import { SubmitButton } from './SubmitButton'
import { useForm } from './useForm'
import { checkConfirm, checkEmail, checkNewPassword } from './validation'

function ResetSteps({ current }: { current: number }) {
  return (
    <Steps
      label="Các bước đặt lại mật khẩu"
      steps={['Email', 'Xác minh', 'Mật khẩu mới']}
      current={current}
    />
  )
}

function BackToLogin() {
  const { state } = useLocation()
  return (
    <Link to="/login" state={state} className={styles.link}>
      Quay lại đăng nhập
    </Link>
  )
}

export function ForgotEmailPage() {
  const { reset, setReset } = useFlow()
  const { state } = useLocation()
  const navigate = useNavigate()
  const form = useForm<'email'>()
  const input = useRef<HTMLInputElement>(null)

  useEffect(() => {
    input.current?.focus()
  }, [])

  const submit = form.handleSubmit(
    ({ email }) => ({ email: checkEmail(email.trim()) }),
    async (values) => {
      const email = values.email.trim()
      await authApi.forgotPassword(email)
      setReset({ email, resendAt: nextResend() })
      await navigate('/forgot-password/code', { state })
    },
  )

  return (
    <AuthLayout
      title="Quên mật khẩu?"
      description="Nhập email bạn đã dùng để đăng ký."
      failure={form.failure}
      footer={<BackToLogin />}
    >
      <ResetSteps current={0} />
      <form noValidate onSubmit={submit} className={styles.form}>
        <Input
          {...form.field('email')}
          ref={input}
          label="Email"
          type="email"
          autoComplete="email"
          placeholder="ban@example.com"
          defaultValue={reset?.email}
        />
        <SubmitButton pending={form.pending}>Gửi mã đặt lại</SubmitButton>
      </form>
    </AuthLayout>
  )
}

export function ForgotCodePage() {
  const { reset, setReset } = useFlow()
  const { state } = useLocation()
  const navigate = useNavigate()
  const form = useForm()

  if (!reset || reset.done) return <Navigate to="/forgot-password" replace state={state} />
  const { email, resendAt } = reset

  async function resend() {
    let notice: string | undefined
    await form.run(async () => {
      notice = (await authApi.forgotPassword(email)).message
      setReset({ email, resendAt: nextResend() })
    })
    return notice
  }

  return (
    <AuthLayout
      title="Kiểm tra email"
      description="Nhập mã trong email để tiếp tục đặt lại mật khẩu."
      failure={form.failure}
      footer={
        <Link to="/forgot-password" state={state} className={styles.link}>
          Dùng địa chỉ email khác
        </Link>
      }
    >
      <ResetSteps current={1} />
      <CodeForm
        email={email}
        submitLabel="Tiếp tục"
        pending={form.pending}
        rejected={reset.rejected}
        resendAt={resendAt}
        onSubmit={(code) => {
          // Backend chỉ kiểm tra mã khi lưu mật khẩu mới.
          setReset({ email, resendAt, code })
          void navigate('/forgot-password/new', { state })
        }}
        onResend={resend}
      />
    </AuthLayout>
  )
}

export function ForgotNewPasswordPage() {
  const { refresh } = useSession()
  const { reset, setReset } = useFlow()
  const { state } = useLocation()
  const form = useForm<'password' | 'confirm'>()

  if (!reset) return <Navigate to="/forgot-password" replace state={state} />
  if (reset.done) return <Navigate to="/forgot-password/done" replace state={state} />
  if (!reset.code) return <Navigate to="/forgot-password/code" replace state={state} />
  const { email, resendAt, code } = reset

  const submit = form.handleSubmit(
    ({ password, confirm }) => ({
      password: checkNewPassword(password),
      confirm: checkConfirm(confirm, password),
    }),
    async ({ password }) => {
      try {
        await authApi.resetPassword(email, code, password)
        // Đổi mật khẩu làm các phiên cũ hết hiệu lực.
        await refresh()
        setReset({ email, resendAt, done: true })
      } catch (error) {
        if (!(error instanceof ApiError) || error.code !== 'invalid_code') throw error
        setReset({ email, resendAt, rejected: error.message })
      }
    },
  )

  return (
    <AuthLayout
      title="Đặt mật khẩu mới"
      description="Chọn mật khẩu mới cho tài khoản của bạn."
      failure={form.failure}
      footer={<BackToLogin />}
    >
      <ResetSteps current={2} />
      <form noValidate onSubmit={submit} className={styles.form}>
        <Input
          {...form.field('password')}
          label="Mật khẩu mới"
          type="password"
          autoComplete="new-password"
          note="Ít nhất 12 ký tự."
        />
        <Input
          {...form.field('confirm')}
          label="Xác nhận mật khẩu mới"
          type="password"
          autoComplete="new-password"
        />
        <SubmitButton pending={form.pending}>Lưu mật khẩu mới</SubmitButton>
      </form>
    </AuthLayout>
  )
}

export function ForgotDonePage() {
  const { reset } = useFlow()
  const { state } = useLocation()

  if (!reset?.done) return <Navigate to="/forgot-password" replace state={state} />
  return (
    <AuthLayout
      title="Đã đổi mật khẩu"
      description="Bạn có thể đăng nhập bằng mật khẩu mới."
    >
      <ResetSteps current={3} />
      <ButtonLink to="/login" state={state} size="lg">
        Đăng nhập
      </ButtonLink>
    </AuthLayout>
  )
}
