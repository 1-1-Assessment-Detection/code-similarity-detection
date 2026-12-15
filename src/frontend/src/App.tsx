import { useEffect, useState } from 'react'
import Header from './components/Header'
import ErrorBoundary from './components/ErrorBoundary'
import type { Pair } from './api'
import HomePage from './pages/HomePage'
import ResultPage from './pages/ResultPage'
import ComparePage from './pages/ComparePage'
import ReportPage from './pages/ReportPage'

type View =
  | { name: 'home' }
  | { name: 'result'; scanId: string }
  | { name: 'compare'; scanId: string; pair: Pair }
  | { name: 'report'; scanId: string; submissionId: string }

// Mỗi màn hình có một địa chỉ riêng (#/...) và được đẩy vào lịch sử trình duyệt,
// để nút Back/Forward và tải lại trang (F5) hoạt động như các trang web thông thường.
const urlOf = (v: View) =>
  v.name === 'home' ? '#/'
    : v.name === 'report' ? `#/reports/${encodeURIComponent(v.scanId)}/${encodeURIComponent(v.submissionId)}`
    : v.name === 'result' ? `#/scans/${encodeURIComponent(v.scanId)}`
      : `#/scans/${encodeURIComponent(v.scanId)}/compare`

function viewFromLocation(): View {
  const saved = history.state as View | null
  if (saved?.name) return saved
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
    return () => window.removeEventListener('popstate', onPop)
  }, [])

  const go = (v: View) => {
    history.pushState(v, '', urlOf(v))
    setView(v)
    window.scrollTo(0, 0)
  }

  return (
    <ErrorBoundary>
      <Header onHome={() => go({ name: 'home' })} />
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
