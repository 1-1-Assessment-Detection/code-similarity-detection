import { createContext, Fragment, use, useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import { ErrorPanel } from '../../components/blocks/ErrorPanel'
import { Button } from '../../components/ui/Button'
import { ApiError } from '../../lib/api'
import { authApi, type User } from '../../lib/auth'
import { tellOtherWindows, useOtherWindows, useWindowReturn } from '../../lib/windows'
import styles from './Auth.module.css'
import { AuthScreen } from './AuthScreen'
import { GoogleSignIn } from './GoogleSignIn'

type State =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'guest' }
  | { status: 'forbidden'; email: string }
  | { status: 'ready'; user: User }

const SessionContext = createContext<{ user: User; logout: () => void } | null>(null)

export function useSession() {
  const session = use(SessionContext)
  if (!session) throw new Error('useSession phải nằm trong SessionGate')
  return session
}

async function readState(): Promise<State> {
  try {
    return { status: 'ready', user: await authApi.developer() }
  } catch (error) {
    const { status, message } = error as ApiError
    if (status === 401) return { status: 'guest' }
    if (status !== 403) return { status: 'error', message }
  }
  try {
    const { user } = await authApi.me()
    return user ? { status: 'forbidden', email: user.email } : { status: 'guest' }
  } catch (error) {
    return { status: 'error', message: (error as ApiError).message }
  }
}

/** Chỉ cho vào các trang bên trong khi đã đăng nhập Google và được cấp quyền. Địa chỉ đang mở giữ nguyên. */
export function SessionGate({ children }: { children: ReactNode }) {
  const [state, setState] = useState<State>({ status: 'loading' })
  const [failure, setFailure] = useState<string>()

  // Nhiều lần hỏi chồng nhau thì chỉ lấy lần cuối, để câu trả lời cũ không hiện lại tài khoản đã đăng xuất.
  const lastAsk = useRef(0)
  const refresh = useCallback(async () => {
    const ask = ++lastAsk.current
    const next = await readState()
    if (ask !== lastAsk.current) return
    // Mất mạng thoáng qua lúc hỏi lại thì giữ trang đang mở.
    setState((current) => (next.status === 'error' && current.status === 'ready' ? current : next))
  }, [])

  useEffect(() => {
    void refresh()
  }, [refresh])

  /** Phiên vừa đổi: ẩn ngay số liệu đang hiện rồi mới hỏi lại. */
  function startOver() {
    setState({ status: 'loading' })
    return refresh()
  }

  useOtherWindows('session', () => void startOver())
  // Phiên có thể đã hết hạn lúc cửa sổ nằm nền. Vẫn đúng tài khoản thì trang và hộp thoại đang mở giữ nguyên.
  useWindowReturn(() => {
    if (state.status === 'ready') void refresh()
  })

  async function run(action: () => Promise<unknown>) {
    setFailure(undefined)
    try {
      await action()
      tellOtherWindows('session')
      await startOver()
    } catch (error) {
      setFailure((error as ApiError).message)
    }
  }

  const logout = () => void run(authApi.logout)

  if (state.status === 'loading') return null

  if (state.status === 'error') {
    return (
      <main className={styles.error}>
        <ErrorPanel title="Không tải được tài khoản" onRetry={() => void refresh()}>
          {state.message}
        </ErrorPanel>
      </main>
    )
  }

  if (state.status === 'guest') {
    return (
      <AuthScreen
        title="Đăng nhập"
        description="Đăng nhập bằng Google để quản lý khóa API."
        failure={failure}
      >
        <GoogleSignIn onCredential={(idToken) => void run(() => authApi.google(idToken))} />
      </AuthScreen>
    )
  }

  if (state.status === 'forbidden') {
    return (
      <AuthScreen
        title="Chưa được cấp quyền"
        description={`Tài khoản ${state.email} chưa có quyền nhà phát triển. Hãy liên hệ quản trị viên để được cấp quyền.`}
        failure={failure}
      >
        <div className={styles.actions}>
          <Button onClick={() => void refresh()}>Thử lại</Button>
          <Button variant="secondary" onClick={logout}>
            Đăng nhập tài khoản khác
          </Button>
        </div>
      </AuthScreen>
    )
  }

  return (
    <SessionContext value={{ user: state.user, logout }}>
      {/* Đổi tài khoản thì dựng lại từ đầu, không mang theo số liệu của tài khoản trước. */}
      <Fragment key={state.user.id}>{children}</Fragment>
    </SessionContext>
  )
}
