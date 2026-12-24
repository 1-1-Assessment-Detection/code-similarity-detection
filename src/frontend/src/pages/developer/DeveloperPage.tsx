import { useState } from 'react'
import chartActive from '../../assets/developer/chart-active.svg'
import chart from '../../assets/developer/chart.svg'
import docActive from '../../assets/developer/doc-active.svg'
import doc from '../../assets/developer/doc.svg'
import keyActive from '../../assets/developer/key-active.svg'
import key from '../../assets/developer/key.svg'
import DocsPage from './DocsPage'
import { account, initialKeys } from './fakeData'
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
}

export default function DeveloperPage({ screen, onNavigate, onHome }: Props) {
  // Giữ ở đây để khóa vừa tạo/đổi tên không mất khi chuyển tab
  const [keys, setKeys] = useState(initialKeys)

  return (
    <div className="dev">
      <aside className="dev-side">
        <button type="button" className="dev-brand" onClick={onHome} title="Về trang quét">
          <span className="dev-logo">&lt;/&gt;</span>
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
          <span className="dev-avatar">{account[0].toUpperCase()}</span>
          {account}
        </div>
      </aside>
      <main className="dev-main">
        <div className="dev-column">
          {screen === 'usage' && <UsagePage keys={keys} onDocs={() => onNavigate('docs')} />}
          {screen === 'keys' && (
            <KeysPage keys={keys} onChange={setKeys} onDocs={() => onNavigate('docs')} onUsage={() => onNavigate('usage')} />
          )}
          {screen === 'docs' && <DocsPage />}
        </div>
      </main>
    </div>
  )
}
