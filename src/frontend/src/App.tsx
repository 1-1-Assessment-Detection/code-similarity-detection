import { useEffect, useState } from 'react'
import Header from './components/Header'
import ErrorBoundary from './components/ErrorBoundary'
import type { Pair } from './api'
import HomePage from './pages/HomePage'
import ResultPage from './pages/ResultPage'
import ComparePage from './pages/ComparePage'
import ReportPage from './pages/ReportPage'
import AccountPage from './pages/AccountPage'
import type { AccountScreen } from './pages/AccountPage'

type View =
  | { name: 'home' }
  | { name: 'account'; screen: AccountScreen }
  | { name: 'result'; scanId: string }
  | { name: 'compare'; scanId: string; pair: Pair }
  | { name: 'report'; scanId: string; submissionId: string }

const accountPaths: Record<AccountScreen, string> = {
  login: '#/account',
  register: '#/account/register',
  forgot: '#/account/forgot-password',
  check: '#/account/check-email',
  inbox: '#/account/inbox',
  reset: '#/account/reset-password',
  expired: '#/account/expired-link',
  success: '#/account/password-updated',
}

// Mỗi màn hình có một địa chỉ riêng (#/...) và được đẩy vào lịch sử trình duyệt,
// để nút Back/Forward và tải lại trang (F5) hoạt động như các trang web thông thường.
function urlOf(view: View) {
  switch (view.name) {
    case 'home': return '#/'
    case 'account': return accountPaths[view.screen]
    case 'report': return `#/reports/${encodeURIComponent(view.scanId)}/${encodeURIComponent(view.submissionId)}`
    case 'result': return `#/scans/${encodeURIComponent(view.scanId)}`
    case 'compare': return `#/scans/${encodeURIComponent(view.scanId)}/compare`
  }
}

function viewFromLocation(): View {
  const accountScreen = (Object.keys(accountPaths) as AccountScreen[])
    .find((screen) => accountPaths[screen] === location.hash)
  if (accountScreen) return { name: 'account', screen: accountScreen }
  const saved = history.state as View | null
  if (saved?.name && saved.name !== 'account') return saved
  const r = location.hash.match(/^#\/reports\/([^/]+)\/([^/]+)$/)
  if (r) return { name: 'report', scanId: decodeURIComponent(r[1]), submissionId: decodeURIComponent(r[2]) }
  const m = location.hash.match(/^#\/scans\/([^/]+)(\/compare)?$/)
  // Trang so sánh cần dữ liệu cặp bài (lưu trong history.state); thiếu thì quay về trang kết quả
  return m ? { name: 'result', scanId: decodeURIComponent(m[1]) } : { name: 'home' }
}

export default function App() {
  const [view, setView] = useState<View>(viewFromLocation)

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

  return (
    <ErrorBoundary>
      <Header accountActive={view.name === 'account'} onHome={() => go({ name: 'home' })}
        onAccount={() => go({ name: 'account', screen: 'login' })} />
      {view.name === 'account' && (
        <AccountPage screen={view.screen} onNavigate={(screen) => go({ name: 'account', screen })} />
      )}
      {view.name === 'home' && <HomePage onView={(scanId) => go({ name: 'result', scanId })} />}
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
