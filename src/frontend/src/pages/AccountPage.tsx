import { useEffect, useState } from 'react'
import type { ReactNode } from 'react'
import AccountForm from './AccountForm'
import './AccountPage.css'

export type AccountScreen = 'login' | 'register' | 'forgot' | 'check' | 'inbox' | 'reset' | 'expired' | 'success'

type RecoveryPreview = {
  email: string
  expiresAt: number
  retryAfter?: number
  used?: boolean
}

const resetLinkLifetime = 15 * 60 * 1000
const resendDelay = 30 * 1000
const stepLabels = ['Email', 'Xác minh', 'Mật khẩu mới']

const headings: Record<AccountScreen, { title: string; subtitle?: string }> = {
  login: { title: 'Đăng nhập', subtitle: 'Truy cập các lượt quét và kết quả so sánh mã nguồn của bạn.' },
  register: { title: 'Đăng ký tài khoản', subtitle: 'Tạo tài khoản Code Similarity để lưu và theo dõi kết quả quét.' },
  forgot: { title: 'Quên mật khẩu?', subtitle: 'Nhập email bạn đã dùng để đăng ký tài khoản Code Similarity.' },
  check: { title: 'Kiểm tra email', subtitle: 'Mở liên kết trong email để tiếp tục đặt lại mật khẩu.' },
  inbox: { title: 'Hộp thư đến' },
  reset: { title: 'Đặt mật khẩu mới', subtitle: 'Chọn mật khẩu mới cho tài khoản Code Similarity của bạn.' },
  expired: { title: 'Liên kết không còn hiệu lực', subtitle: 'Liên kết này đã hết hạn hoặc đã được dùng để đặt lại mật khẩu.' },
  success: { title: 'Đã đổi mật khẩu', subtitle: 'Bản xem trước kết quả đặt lại mật khẩu.' },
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

function ResendEmail({ retryAfter, onResend }: { retryAfter?: number; onResend: () => void }) {
  const [seconds, setSeconds] = useState(() => retryAfter ? Math.max(0, Math.ceil((retryAfter - Date.now()) / 1000)) : 0)

  useEffect(() => {
    if (!retryAfter) return
    const interval = window.setInterval(() => {
      const remaining = Math.max(0, Math.ceil((retryAfter - Date.now()) / 1000))
      setSeconds(remaining)
      if (remaining === 0) window.clearInterval(interval)
    }, 1000)
    return () => window.clearInterval(interval)
  }, [retryAfter])

  return (
    <p className="account-secondary">
      {seconds > 0 ? `Có thể gửi lại sau ${seconds} giây.` : (
        <>Chưa nhận được email? <button type="button" className="account-link" onClick={onResend}>Gửi lại email</button></>
      )}
    </p>
  )
}

type AccountPageProps = {
  screen: AccountScreen
  onNavigate: (screen: AccountScreen) => void
}

export default function AccountPage({ screen, onNavigate }: AccountPageProps) {
  const [profile, setProfile] = useState<{ name: string; email: string }>()
  const [loginEmail, setLoginEmail] = useState<string>()
  const [loginAttempted, setLoginAttempted] = useState(false)
  const [recovery, setRecovery] = useState<RecoveryPreview>()

  function navigate(next: AccountScreen) {
    setLoginAttempted(false)
    onNavigate(next)
  }

  function requestReset(email: string) {
    setRecovery({ email, expiresAt: Date.now() + resetLinkLifetime })
    navigate('check')
  }

  function resendEmail() {
    const now = Date.now()
    if (!recovery || (recovery.retryAfter ?? 0) > now) return
    setRecovery({ email: recovery.email, expiresAt: now + resetLinkLifetime, retryAfter: now + resendDelay })
  }

  function followResetLink(next: 'reset' | 'success', now: number) {
    if (!recovery || recovery.used || recovery.expiresAt <= now) {
      navigate('expired')
      return
    }
    if (next === 'success') {
      setRecovery({ ...recovery, used: true })
      setLoginEmail(recovery.email)
    }
    navigate(next)
  }

  const screenNeedsEmail = screen === 'check' || screen === 'inbox'
  let current = screen
  if (screenNeedsEmail && !recovery) current = 'forgot'
  if (screen === 'reset' && (!recovery || recovery.used)) current = 'expired'
  if (screen === 'success' && !recovery?.used) current = 'expired'

  const link = (label: string, next: AccountScreen) => (
    <button type="button" className="account-link" onClick={() => navigate(next)}>{label}</button>
  )
  const loginLink = link('Quay lại đăng nhập', 'login')

  let content: ReactNode
  let footer: ReactNode
  switch (current) {
    case 'login':
      content = (
        <>
          {profile?.email === loginEmail && profile && !loginAttempted && !recovery?.used && (
            <AccountNotice title="Tạo tài khoản thành công">Bản xem trước giao diện tạo tài khoản.</AccountNotice>
          )}
          {loginAttempted && <p className="account-field-error" role="status">Đăng nhập chưa được kết nối với máy chủ.</p>}
          <AccountForm key="login" kind="login" defaultEmail={loginEmail} onForgot={() => navigate('forgot')}
            onValid={({ email }) => { setLoginEmail(email); setLoginAttempted(true) }} />
        </>
      )
      footer = <>Chưa có tài khoản? {link('Đăng ký', 'register')}</>
      break
    case 'register':
      content = <AccountForm key="register" kind="register" onValid={(value) => {
        setProfile(value)
        setLoginEmail(value.email)
        setRecovery(undefined)
        navigate('login')
      }} />
      footer = <>Đã có tài khoản? {link('Đăng nhập', 'login')}</>
      break
    case 'forgot':
      content = <><RecoverySteps step={1} /><AccountForm key="forgot" kind="forgot" onValid={({ email }) => requestReset(email)} /></>
      footer = loginLink
      break
    case 'check':
      content = (
        <>
          <RecoverySteps step={2} />
          {recovery?.retryAfter && <AccountNotice title="Đã yêu cầu gửi lại email">Hãy dùng liên kết trong email xem trước mới nhất.</AccountNotice>}
          <dl className="account-recipient">
            <dt>Địa chỉ nhận email</dt>
            <dd>{recovery?.email}</dd>
          </dl>
          <p>Đây là bản xem trước của luồng gửi email. Bạn có thể mở mẫu email đặt lại mật khẩu bằng nút bên dưới.</p>
          <button type="button" className="account-action" onClick={() => navigate('inbox')}>Mở hộp thư</button>
          <ResendEmail key={recovery?.retryAfter} retryAfter={recovery?.retryAfter} onResend={resendEmail} />
        </>
      )
      footer = link('Dùng địa chỉ email khác', 'forgot')
      break
    case 'inbox':
      content = (
        <>
          <div className="account-email-header">
            <h2>Đặt lại mật khẩu Code Similarity</h2>
            <p><strong>Từ:</strong> Code Similarity</p>
            <p className="account-small">Đến: {recovery?.email}</p>
          </div>
          <div className="account-email-message">
            <p><strong>{profile?.email === recovery?.email && profile ? `Xin chào ${profile.name},` : 'Xin chào bạn,'}</strong></p>
            <p>Code Similarity đã nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn. Nhấn nút bên dưới để chọn mật khẩu mới.</p>
          </div>
          <button type="button" className="account-action" onClick={() => followResetLink('reset', Date.now())}>
            Đặt lại mật khẩu
          </button>
          <p className="account-small">Liên kết dùng một lần và có hiệu lực trong 15 phút. Nếu bạn không yêu cầu đổi mật khẩu, hãy bỏ qua email này.</p>
          <p className="account-small">Đây là email xem trước trong ứng dụng.</p>
        </>
      )
      footer = link('Quay lại yêu cầu đặt lại', 'forgot')
      break
    case 'reset':
      content = (
        <><RecoverySteps step={3} />
          <AccountForm key="reset" kind="reset" onValid={() => followResetLink('success', Date.now())} />
        </>
      )
      footer = loginLink
      break
    case 'expired':
      content = (
        <>
          <RecoverySteps step={2} />
          <p>Yêu cầu một liên kết mới và mở email gần nhất để tiếp tục.</p>
          <button type="button" className="account-action" onClick={() => navigate('forgot')}>Yêu cầu liên kết mới</button>
        </>
      )
      footer = loginLink
      break
    case 'success':
      content = (
        <>
          <RecoverySteps step={4} />
          <AccountNotice title="Cập nhật thành công">Bản xem trước giao diện đổi mật khẩu.</AccountNotice>
          <button type="button" className="account-action" onClick={() => navigate('login')}>Đăng nhập</button>
        </>
      )
      break
  }

  const { title, subtitle } = headings[current]
  return (
    <main className="main account-page" aria-labelledby="account-title">
      <div className="hero">
        <h1 id="account-title">{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      <div className="account-body">
        <section className="card account-panel" aria-labelledby="account-title">{content}</section>
        {footer && <p className="account-footer">{footer}</p>}
      </div>
    </main>
  )
}
