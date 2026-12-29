import { Link, useLocation, useNavigate } from 'react-router'
import { Input } from '../../components/ui/Input'
import { authApi } from '../../lib/auth'
import { cx } from '../../lib/cx'
import { useSession } from '../../lib/session'
import styles from './Auth.module.css'
import { AuthLayout } from './AuthLayout'
import { nextResend, useFlow } from './flow'
import { GoogleSignIn } from './GoogleSignIn'
import { SubmitButton } from './SubmitButton'
import { useForm } from './useForm'
import { checkConfirm, checkEmail, checkName, checkNewPassword } from './validation'

export function RegisterPage() {
  const { setUser } = useSession()
  const { setPending } = useFlow()
  const { state } = useLocation()
  const navigate = useNavigate()
  const form = useForm<'name' | 'email' | 'password' | 'confirm'>()

  const submit = form.handleSubmit(
    ({ name, email, password, confirm }) => ({
      name: checkName(name.trim()),
      email: checkEmail(email.trim()),
      password: checkNewPassword(password),
      confirm: checkConfirm(confirm, password),
    }),
    async ({ name, password, ...values }) => {
      const email = values.email.trim()
      await authApi.register(name.trim(), email, password)
      setPending({ email, password, resendAt: nextResend() })
      await navigate('/verify-email', { state })
    },
  )

  return (
    <AuthLayout
      title="Tạo tài khoản"
      description="Lưu và theo dõi kết quả của mọi lượt quét."
      failure={form.failure}
      compact
      footer={
        <>
          Đã có tài khoản?{' '}
          <Link to="/login" state={state} className={styles.link}>
            Đăng nhập
          </Link>
        </>
      }
    >
      <form noValidate onSubmit={submit} className={cx(styles.form, styles.compact)}>
        <Input
          {...form.field('name')}
          label="Họ và tên"
          autoComplete="name"
          placeholder="Nhập họ và tên"
        />
        <Input
          {...form.field('email')}
          label="Email"
          type="email"
          autoComplete="email"
          placeholder="ban@example.com"
        />
        <Input
          {...form.field('password')}
          label="Mật khẩu"
          type="password"
          autoComplete="new-password"
          placeholder="Tạo mật khẩu"
          note="Ít nhất 12 ký tự."
        />
        <Input
          {...form.field('confirm')}
          label="Xác nhận mật khẩu"
          type="password"
          autoComplete="new-password"
          placeholder="Nhập lại mật khẩu"
        />
        <SubmitButton pending={form.pending}>Tạo tài khoản</SubmitButton>
      </form>
      <GoogleSignIn
        onCredential={(idToken) =>
          void form.run(async () => setUser((await authApi.google(idToken)).user))
        }
      />
    </AuthLayout>
  )
}
