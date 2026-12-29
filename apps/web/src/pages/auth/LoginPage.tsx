import { Link, useLocation, useNavigate } from 'react-router'
import { Input } from '../../components/ui/Input'
import { cx } from '../../lib/cx'
import { ApiError } from '../../lib/api'
import { authApi } from '../../lib/auth'
import { useSession } from '../../lib/session'
import styles from './Auth.module.css'
import { AuthLayout } from './AuthLayout'
import { nextResend, useFlow } from './flow'
import { GoogleSignIn } from './GoogleSignIn'
import { SubmitButton } from './SubmitButton'
import { useForm } from './useForm'
import { checkEmail, checkPassword } from './validation'

export function LoginPage() {
  const { setUser } = useSession()
  const { setPending } = useFlow()
  const { state } = useLocation()
  const navigate = useNavigate()
  const form = useForm<'email' | 'password'>()

  const submit = form.handleSubmit(
    ({ email, password }) => ({
      email: checkEmail(email.trim()),
      password: checkPassword(password),
    }),
    async (values) => {
      const email = values.email.trim()
      try {
        // Đăng nhập xong, GuestOnly tự chuyển về trang trước đó.
        setUser((await authApi.login(email, values.password)).user)
      } catch (error) {
        if (!(error instanceof ApiError) || error.code !== 'email_not_verified') throw error
        // Đúng mật khẩu nhưng chưa xác thực: backend đã gửi mã mới.
        setPending({ email, password: values.password, resendAt: nextResend() })
        await navigate('/verify-email', { state })
      }
    },
  )

  return (
    <AuthLayout
      title="Đăng nhập"
      description="Xem lại các lượt quét và kết quả so sánh của bạn."
      failure={form.failure}
      footer={
        <>
          Chưa có tài khoản?{' '}
          <Link to="/register" state={state} className={styles.link}>
            Đăng ký
          </Link>
        </>
      }
    >
      <form noValidate onSubmit={submit} className={styles.form}>
        <Input
          {...form.field('email')}
          label="Email"
          type="email"
          autoComplete="email"
          placeholder="ban@example.com"
        />
        <div className={styles.password}>
          <Input
            {...form.field('password')}
            label="Mật khẩu"
            type="password"
            autoComplete="current-password"
            placeholder="Nhập mật khẩu"
          />
          <Link to="/forgot-password" state={state} className={cx(styles.link, styles.forgot)}>
            Quên mật khẩu?
          </Link>
        </div>
        <SubmitButton pending={form.pending}>Đăng nhập</SubmitButton>
      </form>
      <GoogleSignIn
        onCredential={(idToken) =>
          void form.run(async () => setUser((await authApi.google(idToken)).user))
        }
      />
    </AuthLayout>
  )
}
