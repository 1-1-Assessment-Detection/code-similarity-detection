type HeaderProps = {
  accountActive: boolean
  onHome: () => void
  onAccount: () => void
  onApi: () => void
}

export default function Header({ accountActive, onHome, onAccount, onApi }: HeaderProps) {
  return (
    <header className="header">
      <div className="brand">
        <img className="logo" src="/brand/logo.svg" alt="" />
        Code Similarity
      </div>
      <nav className="nav" aria-label="Điều hướng chính">
        <button className={accountActive ? undefined : 'on'} onClick={onHome}>LƯỢT QUÉT</button>
        <button disabled>THỰC NGHIỆM</button>
        <button onClick={onApi}>API</button>
        <button className={accountActive ? 'nav-account on' : 'nav-account'}
          aria-current={accountActive ? 'page' : undefined} onClick={onAccount}>TÀI KHOẢN</button>
      </nav>
    </header>
  )
}
