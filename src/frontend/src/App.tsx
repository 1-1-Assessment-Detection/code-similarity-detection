import { useEffect, useState } from 'react'
import Header from './components/Header'
import ErrorBoundary from './components/ErrorBoundary'
import type { Pair } from './api'
import { getSession, logout, type User } from './auth'
import HomePage from './pages/HomePage'
import ResultPage from './pages/ResultPage'
import ComparePage from './pages/ComparePage'
import ReportPage from './pages/ReportPage'
import AccountPage from './pages/AccountPage'
import type { AccountScreen } from './pages/AccountPage'
import DeveloperPage from './pages/developer/DeveloperPage'
import type { DeveloperScreen } from './pages/developer/DeveloperPage'

type View =
  | { name: 'home' }
  | { name: 'account'; screen: AccountScreen }
  | { name: 'developer'; screen: DeveloperScreen }
  | { name: 'result'; scanId: string }
  | { name: 'compare'; scanId: string; pair: Pair }
  | { name: 'report'; scanId: string; submissionId: string }

const accountPaths: Record<AccountScreen, string> = {
  login: '#/account',
  register: '#/account/register',
  verify: '#/account/verify-email',
  forgot: '#/account/forgot-password',
  check: '#/account/check-email',
  reset: '#/account/reset-password',
  success: '#/account/password-updated',
}

const developerPaths: Record<DeveloperScreen, string> = {
  usage: '#/developer',
  keys: '#/developer/keys',
  docs: '#/developer/docs',
  logs: '#/developer/logs',
}

// Mỗi màn hình có một địa chỉ riêng (#/...) và được đẩy vào lịch sử trình duyệt,
// để nút Back/Forward và tải lại trang (F5) hoạt động như các trang web thông thường.
function urlOf(view: View) {
  switch (view.name) {
    case 'home': return '#/'
    case 'account': return accountPaths[view.screen]
    case 'developer': return developerPaths[view.screen]
    case 'report': return `#/reports/${encodeURIComponent(view.scanId)}/${encodeURIComponent(view.submissionId)}`
    case 'result': return `#/scans/${encodeURIComponent(view.scanId)}`
    case 'compare': return `#/scans/${encodeURIComponent(view.scanId)}/compare`
  }
}

function viewFromLocation(): View {
  const accountScreen = (Object.keys(accountPaths) as AccountScreen[])
    .find((screen) => accountPaths[screen] === location.hash)
  if (accountScreen) return { name: 'account', screen: accountScreen }
  const developerScreen = (Object.keys(developerPaths) as DeveloperScreen[])
    .find((screen) => developerPaths[screen] === location.hash)
  if (developerScreen) return { name: 'developer', screen: developerScreen }
  const saved = history.state as View | null
  if (saved?.name && saved.name !== 'account' && saved.name !== 'developer') return saved
  const r = location.hash.match(/^#\/reports\/([^/]+)\/([^/]+)$/)
  if (r) return { name: 'report', scanId: decodeURIComponent(r[1]), submissionId: decodeURIComponent(r[2]) }
  const m = location.hash.match(/^#\/scans\/([^/]+)(\/compare)?$/)
  // Trang so sánh cần dữ liệu cặp bài (lưu trong history.state); thiếu thì quay về trang kết quả
  return m ? { name: 'result', scanId: decodeURIComponent(m[1]) } : { name: 'home' }
}

export default function App() {
  const [view, setView] = useState<View>(viewFromLocation)
  const [user, setUser] = useState<User | null>(null)

  useEffect(() => {
    getSession().then((s) => setUser(s.user)).catch(() => { /* coi như chưa đăng nhập */ })
  }, [])

  useEffect(() => {
    const onPop = () => setView(viewFromLocation())
    window.addEventListener('popstate', onPop)
    window.addEventListener('hashchange', onPop)
    return () => {
      window.removeEventListener('popstate', onPop)
      window.removeEventListener('hashchange', onPop)
    }
  }, [])

  const go = (v: View) => {
    history.pushState(v, '', urlOf(v))
    setView(v)
    window.scrollTo(0, 0)
  }

  // Thay (không thêm) mục lịch sử, để nút Back không quay lại màn đăng nhập
  const signedIn = (u: User) => {
    setUser(u)
    history.replaceState({ name: 'home' }, '', '#/')
    setView({ name: 'home' })
  }

  const signOut = async () => {
    try { await logout() } catch { return false }
    setUser(null)
    return true
  }

  // Khu vực API có thanh bên riêng theo thiết kế nên không dùng Header chung
  if (view.name === 'developer') {
    return (
      <ErrorBoundary>
        <DeveloperPage screen={view.screen} onNavigate={(screen) => go({ name: 'developer', screen })}
          onHome={() => go({ name: 'home' })} account={user?.email ?? null} onSignOut={signOut} />
      </ErrorBoundary>
    )
  }

  return (
    <ErrorBoundary>
      <Header accountActive={view.name === 'account'} onHome={() => go({ name: 'home' })}
        onAccount={() => go({ name: 'account', screen: 'login' })}
        onApi={() => go({ name: 'developer', screen: 'usage' })} />
      {view.name === 'account' && (
        <AccountPage screen={view.screen} onNavigate={(screen) => go({ name: 'account', screen })}
          user={user} onSignedIn={signedIn} onSignOut={signOut} />
      )}
      {view.name === 'home' && (
        // key: đổi tài khoản thì tải lại lịch sử
        <HomePage key={user?.id ?? 'guest'} signedIn={user !== null}
          onLogin={() => go({ name: 'account', screen: 'login' })}
          onView={(scanId) => go({ name: 'result', scanId })} />
      )}
      {view.name === 'result' && (
        <ResultPage scanId={view.scanId} onBack={() => go({ name: 'home' })}
          onCompare={(pair) => go({ name: 'compare', scanId: view.scanId, pair })} />
      )}
      {view.name === 'report' && (
        <ReportPage scanId={view.scanId} submissionId={view.submissionId}
          onFull={() => go({ name: 'result', scanId: view.scanId })} />
      )}
      {view.name === 'compare' && (
        <ComparePage scanId={view.scanId} pair={view.pair}
          onBack={() => go({ name: 'result', scanId: view.scanId })} />
      )}
    </ErrorBoundary>
  )
}
