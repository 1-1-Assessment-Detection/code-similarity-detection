import chartActive from '../../assets/developer/chart-active.svg'
import chart from '../../assets/developer/chart.svg'
import docActive from '../../assets/developer/doc-active.svg'
import doc from '../../assets/developer/doc.svg'
import keyActive from '../../assets/developer/key-active.svg'
import key from '../../assets/developer/key.svg'
import logActive from '../../assets/developer/log-active.svg'
import log from '../../assets/developer/log.svg'
import { useState, type CSSProperties } from 'react'
import DocsPage from './DocsPage'
import KeysPage from './KeysPage'
import LogsPage from './LogsPage'
import UsagePage from './UsagePage'
import { toast } from './toast'
import { Toaster } from './ui'
import './developer.css'

export type DeveloperScreen = 'usage' | 'keys' | 'docs' | 'logs'

const items: { screen: DeveloperScreen; label: string; icon: string; activeIcon: string }[] = [
  { screen: 'usage', label: 'Mức sử dụng', icon: chart, activeIcon: chartActive },
  { screen: 'keys', label: 'Khóa API', icon: key, activeIcon: keyActive },
  { screen: 'docs', label: 'Tài liệu API', icon: doc, activeIcon: docActive },
  { screen: 'logs', label: 'Logs', icon: log, activeIcon: logActive },
]

type Props = {
  screen: DeveloperScreen
  onNavigate: (screen: DeveloperScreen) => void
  onHome: () => void
  // Email giảng viên đang đăng nhập; null = chưa đăng nhập
  account: string | null
  // Trả về false khi không đăng xuất được
  onSignOut: () => Promise<boolean>
}

const themeKey = 'dev-theme'
const collapsedKey = 'dev-menu-collapsed'

export default function DeveloperPage({ screen, onNavigate, onHome, account, onSignOut }: Props) {
  // Nền tối là mặc định; lựa chọn được nhớ trên trình duyệt này
  const [light, setLight] = useState(() => localStorage.getItem(themeKey) === 'light')
  const toggleTheme = () => {
    localStorage.setItem(themeKey, light ? 'dark' : 'light')
    setLight(!light)
  }
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem(collapsedKey) === '1')
  const toggleMenu = () => {
    localStorage.setItem(collapsedKey, collapsed ? '0' : '1')
    setCollapsed(!collapsed)
  }
  const signOut = async () => {
    if (await onSignOut()) toast('Đã đăng xuất')
    else toast('Không đăng xuất được, hãy thử lại', 'error')
  }
  // Thu gọn thì chữ bị ẩn, rê chuột vào biểu tượng để xem tên
  const hint = (label: string) => (collapsed ? label : undefined)
  const themeLabel = light ? 'Chuyển nền tối' : 'Chuyển nền sáng'

  return (
    <div className="dev" data-theme={light ? 'light' : 'dark'} data-collapsed={collapsed || undefined}>
      <aside className="dev-side">
        <div className="dev-top">
          <button type="button" className="dev-brand" onClick={onHome} title="Về trang quét">
            <img className="dev-logo" src="/brand/logo-coral.svg" alt="" />
            <span>Code Similarity API</span>
          </button>
          <button type="button" className="dev-collapse" aria-expanded={!collapsed} aria-label={collapsed ? 'Mở rộng menu' : 'Thu gọn menu'}
            title={collapsed ? 'Mở rộng menu' : 'Thu gọn menu'} onClick={toggleMenu}>
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
              <path d="M6 4h12a3 3 0 0 1 3 3v10a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V7a3 3 0 0 1 3-3ZM9 4v16" />
            </svg>
          </button>
        </div>
        <nav aria-label="Khu vực API" style={{ '--active': items.findIndex((i) => i.screen === screen) } as CSSProperties}>
          {items.map((item) => (
            <button key={item.screen} type="button" aria-current={screen === item.screen ? 'page' : undefined}
              title={hint(item.label)} onClick={() => onNavigate(item.screen)}>
              <img src={screen === item.screen ? item.activeIcon : item.icon} alt="" />
              <span>{item.label}</span>
            </button>
          ))}
        </nav>
        <button type="button" className="dev-tool dev-theme" title={hint(themeLabel)} onClick={toggleTheme}>
          <svg key={String(light)} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            {light
              ? <path d="M20 14.5A8.5 8.5 0 0 1 9.5 4a8.5 8.5 0 1 0 10.5 10.5Z" />
              : <path d="M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8ZM12 2v2M12 20v2M2 12h2M20 12h2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />}
          </svg>
          <span>{themeLabel}</span>
        </button>
        <div className="dev-account" data-signed-in={account !== null || undefined}>
          <span className="dev-avatar" title={hint(account ?? 'Chưa đăng nhập')}>{account ? account[0].toUpperCase() : (
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden="true">
              <path d="M12 12a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM4.5 20a7.5 7.5 0 0 1 15 0" />
            </svg>
          )}</span>
          <span className="dev-email" title={account ?? undefined}>{account ?? 'Chưa đăng nhập'}</span>
          {account && (
            <button type="button" className="dev-icon" aria-label="Đăng xuất" title="Đăng xuất" onClick={signOut}>
              <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="M10 4H6a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4M15 8l4 4-4 4M19 12H9" />
              </svg>
            </button>
          )}
        </div>
      </aside>
      <main className="dev-main">
        {/* key: đổi trang thì nội dung hiện vào lại từ đầu */}
        <div key={screen} className="dev-column">
          {screen === 'usage' && <UsagePage />}
          {screen === 'keys' && <KeysPage />}
          {screen === 'docs' && <DocsPage />}
          {screen === 'logs' && <LogsPage />}
        </div>
      </main>
      <Toaster />
    </div>
  )
}
