type HeaderProps = {
  accountActive: boolean
  onHome: () => void
  onAccount: () => void
}

export default function Header({ accountActive, onHome, onAccount }: HeaderProps) {
  return (
    <header className="header">
      <div className="brand">
        <div className="logo">&lt;/&gt;</div>
        Code Similarity
      </div>
      <nav className="nav" aria-label="Điều hướng chính">
        <button className={accountActive ? undefined : 'on'} onClick={onHome}>LƯỢT QUÉT</button>
        <button disabled>THỰC NGHIỆM</button>
        <button className={accountActive ? 'nav-account on' : 'nav-account'}
          aria-current={accountActive ? 'page' : undefined} onClick={onAccount}>TÀI KHOẢN</button>
      </nav>
    </header>
  )
}
