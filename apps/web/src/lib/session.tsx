import { createContext, Fragment, use, useCallback, useEffect, useRef, useState } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { Button } from '../components/ui/Button'
import { EmptyState } from '../components/ui/EmptyState'
import { authApi, type User } from './auth'
import { tellSessionChanged, useSessionChanged, useWindowReturn } from './windows'

type SessionValue = {
  status: 'loading' | 'ready' | 'error'
  user: User | null
  /** Gọi ngay sau khi đăng nhập hoặc đăng xuất. */
  setUser: (user: User | null) => void
  /** Hỏi lại backend xem còn đăng nhập không. */
  refresh: () => Promise<void>
}

const SessionContext = createContext<SessionValue | null>(null)

export function useSession() {
  const session = use(SessionContext)
  if (!session) throw new Error('useSession phải nằm trong SessionLayout')
  return session
}

type Answer = Pick<SessionValue, 'status' | 'user'>
/** `departures`: số lần có tài khoản rời khỏi cửa sổ này. */
type State = Answer & { departures: number }

function nextState(current: State, { status, user }: Answer): State {
  // Hỏi lại mà vẫn như cũ thì giữ nguyên, để trang đang mở không tải lại.
  if (status === 'ready' && current.status === 'ready' && user?.id === current.user?.id) return current
  const left = current.user !== null && current.user.id !== user?.id
  return { status, user, departures: current.departures + (left ? 1 : 0) }
}

export function SessionLayout() {
  const [state, setState] = useState<State>({ status: 'loading', user: null, departures: 0 })

  // Chỉ lấy câu trả lời mới nhất, để câu trả lời cũ không hiện lại tài khoản đã đăng xuất.
  const lastAsk = useRef(0)
  const ask = useCallback(async (keepOnError: boolean) => {
    const id = ++lastAsk.current
    const answer = await authApi.me().then(
      ({ user }): Answer => ({ status: 'ready', user }),
      (): Answer => ({ status: 'error', user: null }),
    )
    if (id !== lastAsk.current || (keepOnError && answer.status === 'error')) return
    setState((current) => nextState(current, answer))
  }, [])

  const refresh = useCallback(() => ask(false), [ask])
  const setUser = useCallback((user: User | null) => {
    lastAsk.current++
    setState((current) => nextState(current, { status: 'ready', user }))
    tellSessionChanged()
  }, [])

  useEffect(() => {
    void refresh()
  }, [refresh])

  useSessionChanged(() => {
    // Ẩn ngay dữ liệu của tài khoản cũ rồi mới hỏi lại.
    setState((current) => nextState(current, { status: 'loading', user: null }))
    void refresh()
  })
  // Phiên có thể đã hết hạn lúc cửa sổ nằm nền. Mất mạng thoáng qua thì giữ trang đang mở.
  useWindowReturn(() => {
    if (state.status === 'ready') void ask(true)
  })

  return (
    <SessionContext value={{ status: state.status, user: state.user, setUser, refresh }}>
      {/* Tài khoản rời đi thì dựng lại trang từ đầu, không giữ dữ liệu của tài khoản đó. */}
      <Fragment key={state.departures}>
        <Outlet />
      </Fragment>
    </SessionContext>
  )
}

/** Trang cần đăng nhập. Nhớ địa chỉ đang mở để quay lại sau khi đăng nhập. */
export function RequireAuth() {
  const { status, user, refresh } = useSession()
  const { pathname, search, hash } = useLocation()

  if (status === 'loading') return null
  if (status === 'error') {
    return (
      <main>
        <EmptyState
          icon="circle-alert"
          tone="error"
          title="Không tải được tài khoản"
          description="Máy chủ chưa phản hồi. Kiểm tra kết nối mạng rồi thử lại."
          action={
            <Button variant="secondary" icon="rotate-ccw" onClick={() => void refresh()}>
              Thử lại
            </Button>
          }
        />
      </main>
    )
  }
  if (!user) return <Navigate to="/login" replace state={{ from: pathname + search + hash }} />
  return <Outlet />
}

/** Trang đăng nhập, đăng ký. Đăng nhập xong thì tự về trang trước đó. */
export function GuestOnly() {
  const { status, user } = useSession()
  const { state } = useLocation()

  if (status === 'loading') return null
  if (user) {
    const from: unknown = state?.from
    return <Navigate to={typeof from === 'string' ? from : '/'} replace />
  }
  return <Outlet />
}
