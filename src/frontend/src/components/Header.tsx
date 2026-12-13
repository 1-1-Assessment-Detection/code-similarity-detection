export default function Header({ onHome }: { onHome: () => void }) {
  return (
    <header className="header">
      <div className="brand">
        <div className="logo">&lt;/&gt;</div>
        Code Similarity
      </div>
      <nav className="nav">
        <button className="on" onClick={onHome}>LƯỢT QUÉT</button>
        <button disabled>THỰC NGHIỆM</button>
      </nav>
    </header>
  )
}
