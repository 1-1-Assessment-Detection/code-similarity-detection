import { useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import { ApiError } from '../api'
import { forgotPassword, getAuthConfig, login, loginGoogle, register, resetPassword, verifyEmail, type User } from '../auth'
import GoogleButton from '../components/GoogleButton'
import AccountForm from './AccountForm'
import './AccountPage.css'

export type AccountScreen = 'login' | 'register' | 'verify' | 'forgot' | 'check' | 'reset' | 'success'

// Đăng ký đang chờ nhập mã (cần lại mật khẩu khi xác thực)
type Signup = { email: string; password: string; retryAfter: number }
// Đặt lại mật khẩu: máy chủ chỉ kiểm mã khi lưu mật khẩu mới
type Recovery = { email: string; code?: string; retryAfter: number; done?: boolean }

const resendDelay = 60 * 1000 // khớp thời gian chờ gửi lại của máy chủ
const stepLabels = ['Email', 'Xác minh', 'Mật khẩu mới']

const headings: Record<AccountScreen, { title: string; subtitle?: string }> = {
  login: { title: 'Đăng nhập', subtitle: 'Truy cập các lượt quét và kết quả so sánh mã nguồn của bạn.' },
  register: { title: 'Đăng ký tài khoản', subtitle: 'Tạo tài khoản Code Similarity để lưu và theo dõi kết quả quét.' },
  verify: { title: 'Xác thực email', subtitle: 'Nhập mã vừa gửi tới email của bạn để kích hoạt tài khoản.' },
  forgot: { title: 'Quên mật khẩu?', subtitle: 'Nhập email bạn đã dùng để đăng ký tài khoản Code Similarity.' },
  check: { title: 'Kiểm tra email', subtitle: 'Nhập mã trong email để tiếp tục đặt lại mật khẩu.' },
  reset: { title: 'Đặt mật khẩu mới', subtitle: 'Chọn mật khẩu mới cho tài khoản Code Similarity của bạn.' },
  success: { title: 'Đã đổi mật khẩu', subtitle: 'Bạn có thể đăng nhập bằng mật khẩu mới.' },
}

function RecoverySteps({ step }: { step: 1 | 2 | 3 | 4 }) {
  return (
    <ol className="account-steps" aria-label="Tiến trình đặt lại mật khẩu">
      {stepLabels.map((label, index) => (
        <li key={label} className={index < step ? 'reached' : undefined}
          aria-current={index + 1 === step ? 'step' : undefined}>{index + 1}. {label}</li>
      ))}
    </ol>
  )
}

function AccountNotice({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="account-notice" role="status">
      <strong>{title}</strong>
      <p>{children}</p>
    </div>
  )
}

const secondsUntil = (time: number) => Math.max(0, Math.ceil((time - Date.now()) / 1000))

function ResendCode({ retryAfter, onResend }: { retryAfter: number; onResend: () => void }) {
  const [seconds, setSeconds] = useState(() => secondsUntil(retryAfter))

  useEffect(() => {
    const interval = window.setInterval(() => {
      const remaining = secondsUntil(retryAfter)
      setSeconds(remaining)
      if (remaining === 0) window.clearInterval(interval)
    }, 1000)
    return () => window.clearInterval(interval)
  }, [retryAfter])

  return (
    <p className="account-secondary">
      {seconds > 0 ? `Có thể gửi lại sau ${seconds} giây.` : (
        <>Chưa nhận được email? <button type="button" className="account-link" onClick={onResend}>Gửi lại mã</button></>
      )}
    </p>
  )
}

type AccountPageProps = {
  screen: AccountScreen
  onNavigate: (screen: AccountScreen) => void
  user: User | null
  onSignedIn: (user: User) => void
  onSignOut: () => void
}

export default function AccountPage({ screen, onNavigate, user, onSignedIn, onSignOut }: AccountPageProps) {
  const [loginEmail, setLoginEmail] = useState<string>()
  const [signup, setSignup] = useState<Signup>()
  const [recovery, setRecovery] = useState<Recovery>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [googleClientId, setGoogleClientId] = useState<string | null>(null)

  useEffect(() => {
    getAuthConfig().then((c) => setGoogleClientId(c.google_client_id)).catch(() => { /* không có nút Google */ })
  }, [])

  function navigate(next: AccountScreen, message = '', problem = '') {
    setNotice(message)
    setError(problem)
    onNavigate(next)
  }

  async function run(work: () => Promise<void>) {
    setBusy(true)
    setError('')
    try {
      await work()
    } catch (e) {
      setError((e as Error).message)
    } finally {
      setBusy(false)
    }
  }

  const done = (session: { user: User | null }) => { if (session.user) onSignedIn(session.user) }

  // Đăng nhập khi email chưa xác thực: máy chủ gửi mã rồi báo lỗi riêng
  async function signIn(email: string, password: string) {
    try {
      done(await login(email, password))
    } catch (e) {
      if (!(e instanceof ApiError && e.code === 'email_not_verified')) throw e
      setSignup({ email, password, retryAfter: Date.now() + resendDelay })
      navigate('verify', e.message)
    }
  }

  async function requestCode(email: string) {
    const { message } = await forgotPassword(email)
    setRecovery({ email, retryAfter: Date.now() + resendDelay })
    navigate('check', message)
  }

  // Tải lại trang giữa chừng thì dữ liệu nhập mất, quay về bước đầu
  let current = screen
  if (screen === 'verify' && !signup) current = 'register'
  if (screen === 'check' && !recovery) current = 'forgot'
  if (screen === 'reset' && !recovery?.code) current = recovery ? 'check' : 'forgot'
  if (screen === 'success' && !recovery?.done) current = 'login'

  const link = (label: string, next: AccountScreen) => (
    <button type="button" className="account-link" onClick={() => navigate(next)}>{label}</button>
  )
  const loginLink = link('Quay lại đăng nhập', 'login')
  const google = googleClientId && (
    <>
      <span className="account-or">hoặc</span>
      <GoogleButton clientId={googleClientId} onToken={(t) => run(async () => done(await loginGoogle(t)))} />
    </>
  )

  let content: ReactNode
  let footer: ReactNode
  switch (current) {
    case 'login':
      content = (
        <>
          <AccountForm key="login" kind="login" busy={busy} defaultEmail={loginEmail} onForgot={() => navigate('forgot')}
            onValid={({ email, password }) => run(() => signIn(email, password))} />
          {google}
        </>
      )
      footer = <>Chưa có tài khoản? {link('Đăng ký', 'register')}</>
      break
    case 'register':
      content = (
        <>
          <AccountForm key="register" kind="register" busy={busy} onValid={({ name, email, password }) => run(async () => {
            const { message } = await register(name, email, password)
            setSignup({ email, password, retryAfter: Date.now() + resendDelay })
            setLoginEmail(email)
            navigate('verify', message)
          })} />
          {google}
        </>
      )
      footer = <>Đã có tài khoản? {link('Đăng nhập', 'login')}</>
      break
    case 'verify': {
      const { email, password, retryAfter } = signup!
      content = (
        <>
          <dl className="account-recipient"><dt>Địa chỉ nhận email</dt><dd>{email}</dd></dl>
          <AccountForm key="verify" kind="verify" busy={busy}
            onValid={({ code }) => run(async () => done(await verifyEmail(email, code, password)))} />
          {/* Đăng nhập lại với tài khoản chưa xác thực = xin mã mới */}
          <ResendCode key={retryAfter} retryAfter={retryAfter} onResend={() => run(() => signIn(email, password))} />
        </>
      )
      footer = link('Đăng ký lại', 'register')
      break
    }
    case 'forgot':
      content = (
        <>
          <RecoverySteps step={1} />
          <AccountForm key="forgot" kind="forgot" busy={busy} defaultEmail={loginEmail}
            onValid={({ email }) => run(() => requestCode(email))} />
        </>
      )
      footer = loginLink
      break
    case 'check': {
      const { email, retryAfter } = recovery!
      content = (
        <>
          <RecoverySteps step={2} />
          <dl className="account-recipient"><dt>Địa chỉ nhận email</dt><dd>{email}</dd></dl>
          <AccountForm key="check" kind="check" busy={busy} onValid={({ code }) => {
            setRecovery({ email, retryAfter, code })
            navigate('reset')
          }} />
          <ResendCode key={retryAfter} retryAfter={retryAfter} onResend={() => run(() => requestCode(email))} />
        </>
      )
      footer = link('Dùng địa chỉ email khác', 'forgot')
      break
    }
    case 'reset': {
      const { email, code, retryAfter } = recovery!
      content = (
        <>
          <RecoverySteps step={3} />
          <AccountForm key="reset" kind="reset" busy={busy} onValid={({ password }) => run(async () => {
            try {
              await resetPassword(email, code!, password)
            } catch (e) {
              if (!(e instanceof ApiError && e.code === 'invalid_code')) throw e
              setRecovery({ email, retryAfter })
              navigate('check', '', e.message)
              return
            }
            setRecovery({ email, retryAfter, done: true })
            setLoginEmail(email)
            navigate('success')
          })} />
        </>
      )
      footer = loginLink
      break
    }
    case 'success':
      content = (
        <>
          <RecoverySteps step={4} />
          <AccountNotice title="Cập nhật thành công">Mật khẩu của bạn đã được đổi.</AccountNotice>
          <button type="button" className="account-action" onClick={() => navigate('login')}>Đăng nhập</button>
        </>
      )
      break
  }

  let { title, subtitle } = headings[current]
  if (user && current !== 'success') {
    title = 'Tài khoản'
    subtitle = undefined
    footer = undefined
    content = (
      <>
        <dl className="account-recipient"><dt>Đang đăng nhập</dt><dd>{user.name || user.email}</dd></dl>
        {user.name && <p>{user.email}</p>}
        <button type="button" className="account-action" onClick={onSignOut}>Đăng xuất</button>
      </>
    )
  }

  return (
    <main className="main account-page" aria-labelledby="account-title">
      <div className="hero">
        <h1 id="account-title">{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      <div className="account-body">
        <section className="card account-panel" aria-labelledby="account-title">
          {!user && notice && <AccountNotice title="Kiểm tra email">{notice}</AccountNotice>}
          {!user && error && <p className="account-field-error" role="alert">{error}</p>}
          {content}
        </section>
        {footer && <p className="account-footer">{footer}</p>}
      </div>
    </main>
  )
}
