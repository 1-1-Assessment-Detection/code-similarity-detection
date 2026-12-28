import chartActive from '../../assets/developer/chart-active.svg'
import chart from '../../assets/developer/chart.svg'
import docActive from '../../assets/developer/doc-active.svg'
import doc from '../../assets/developer/doc.svg'
import keyActive from '../../assets/developer/key-active.svg'
import key from '../../assets/developer/key.svg'
import DocsPage from './DocsPage'
import KeysPage from './KeysPage'
import UsagePage from './UsagePage'
import './developer.css'

export type DeveloperScreen = 'usage' | 'keys' | 'docs'

const items: { screen: DeveloperScreen; label: string; icon: string; activeIcon: string }[] = [
  { screen: 'usage', label: 'Usage', icon: chart, activeIcon: chartActive },
  { screen: 'keys', label: 'API Keys', icon: key, activeIcon: keyActive },
  { screen: 'docs', label: 'Tài liệu API', icon: doc, activeIcon: docActive },
]

type Props = {
  screen: DeveloperScreen
  onNavigate: (screen: DeveloperScreen) => void
  onHome: () => void
  // Email giảng viên đang đăng nhập; null = chưa đăng nhập
  account: string | null
}

export default function DeveloperPage({ screen, onNavigate, onHome, account }: Props) {
  return (
    <div className="dev">
      <aside className="dev-side">
        <button type="button" className="dev-brand" onClick={onHome} title="Về trang quét">
          <img className="dev-logo" src="/brand/logo-coral.svg" alt="" />
          Code Similarity API
        </button>
        <nav aria-label="Khu vực API">
          {items.map((item) => (
            <button key={item.screen} type="button" aria-current={screen === item.screen ? 'page' : undefined}
              onClick={() => onNavigate(item.screen)}>
              <img src={screen === item.screen ? item.activeIcon : item.icon} alt="" />
              {item.label}
            </button>
          ))}
        </nav>
        <div className="dev-account">
          <span className="dev-avatar">{(account ?? '?')[0].toUpperCase()}</span>
          {account ?? 'Chưa đăng nhập'}
        </div>
      </aside>
      <main className="dev-main">
        <div className="dev-column">
          {screen === 'usage' && <UsagePage onDocs={() => onNavigate('docs')} />}
          {screen === 'keys' && (
            <KeysPage onDocs={() => onNavigate('docs')} onUsage={() => onNavigate('usage')} />
          )}
          {screen === 'docs' && <DocsPage />}
        </div>
      </main>
    </div>
  )
}
