import { createContext, use, useCallback, useEffect, useState } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'
import { Button } from '../components/ui/Button'
import { EmptyState } from '../components/ui/EmptyState'
import { authApi, type User } from './auth'

type SessionValue = {
  status: 'loading' | 'ready' | 'error'
  user: User | null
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

export function SessionLayout() {
  const [state, setState] = useState<Pick<SessionValue, 'status' | 'user'>>({
    status: 'loading',
    user: null,
  })

  const setUser = useCallback((user: User | null) => setState({ status: 'ready', user }), [])
  const refresh = useCallback(
    () =>
      authApi.me().then(
        ({ user }) => setState({ status: 'ready', user }),
        () => setState({ status: 'error', user: null }),
      ),
    [],
  )

  useEffect(() => {
    void refresh()
  }, [refresh])

  return (
    <SessionContext value={{ ...state, setUser, refresh }}>
      <Outlet />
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
