import Icon from './Icon';

export default function Header({ meta, theme, onThemeToggle, onMenuOpen }) {
  return (
    <header className="topbar">
      <button className="icon-button menu-button" type="button" onClick={onMenuOpen} aria-label="Mở menu">
        <Icon name="menu" />
      </button>
      <div className="page-heading">
        <span className="eyebrow">{meta.eyebrow}</span>
        <h1>{meta.title}</h1>
        <p>{meta.description}</p>
      </div>
      <div className="topbar-actions">
        <div className="api-status"><span /> API hoạt động</div>
        <button
          className="theme-toggle"
          type="button"
          onClick={onThemeToggle}
          aria-label={theme === 'light' ? 'Chuyển sang chế độ tối' : 'Chuyển sang chế độ sáng'}
          title={theme === 'light' ? 'Chế độ tối' : 'Chế độ sáng'}
        >
          <span className={theme === 'light' ? 'active' : ''}><Icon name="sun" size={16} /></span>
          <span className={theme === 'dark' ? 'active' : ''}><Icon name="moon" size={16} /></span>
        </button>
      </div>
    </header>
  );
}
