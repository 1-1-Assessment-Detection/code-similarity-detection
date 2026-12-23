import { useEffect, useState } from 'react'
import { ChartIcon, DocIcon, KeyIcon } from './components/Icons.tsx'
import { DocsPage } from './pages/DocsPage.tsx'
import { KeysPage } from './pages/KeysPage.tsx'
import { UsagePage } from './pages/UsagePage.tsx'
import { parseRoute, type Page } from './route.ts'

const NAV: { page: Page; label: string; icon: React.ReactNode }[] = [
  { page: 'usage', label: 'Usage', icon: <ChartIcon /> },
  { page: 'keys', label: 'API Keys', icon: <KeyIcon /> },
  { page: 'docs', label: 'Tài liệu API', icon: <DocIcon /> },
]

export default function App() {
  const [route, setRoute] = useState(() => parseRoute(window.location.hash))

  useEffect(() => {
    const onHash = () => { setRoute(parseRoute(window.location.hash)); window.scrollTo(0, 0) }
    window.addEventListener('hashchange', onHash)
    return () => window.removeEventListener('hashchange', onHash)
  }, [])

  return (
    <div className="app">
      <aside className="sidebar">
        <div className="brand">
          <span className="logo">&lt;/&gt;</span>
          <span>Code Similarity API</span>
        </div>
        <nav className="nav">
          {NAV.map(n => (
            <a key={n.page} href={`#/${n.page}`} className={'nav-item' + (route.page === n.page ? ' on' : '')}
              aria-current={route.page === n.page ? 'page' : undefined}>
              {n.icon}<span>{n.label}</span>
            </a>
          ))}
        </nav>
        {/* Chân menu dành cho tài khoản, hiện khi có đăng nhập */}
      </aside>
      <main className="content">
        <div className="column">
          {route.page === 'usage' && <UsagePage params={route.params} />}
          {route.page === 'keys' && <KeysPage />}
          {route.page === 'docs' && <DocsPage />}
        </div>
      </main>
    </div>
  )
}
