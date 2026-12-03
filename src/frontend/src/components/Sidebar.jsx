import Icon from './Icon';
import SidebarIllustration from './SidebarIllustration';

const navigationItems = [
  { id: 'create-scan', label: 'Tạo phiên quét', index: '01' },
  { id: 'scans', label: 'Phiên quét', index: '02' },
  { id: 'ranking', label: 'Xếp hạng', index: '03' },
  { id: 'compare', label: 'So sánh code', index: '04' },
  { id: 'clusters', label: 'Cluster Graph', index: '05' },
];

export default function Sidebar({ activePage, isOpen, onClose }) {
  return (
    <>
      <aside className={`sidebar ${isOpen ? 'is-open' : ''}`}>
        <div className="brand">
          <div className="brand-mark">&lt;/&gt;</div>
          <div>
            <strong>CodeLens</strong>
            <span>Similarity Lab</span>
          </div>
        </div>

        <button className="sidebar-close" type="button" onClick={onClose} aria-label="Đóng menu">
          <Icon name="close" />
        </button>

        <nav className="main-nav" aria-label="Điều hướng chính">
          {navigationItems.map((item) => (
            <a
              className={`nav-item ${activePage === item.id ? 'active' : ''}`}
              href={`#/${item.id}`}
              key={item.id}
              onClick={onClose}
            >
              <span className="nav-index">{item.index}</span>
              <span>{item.label}</span>
            </a>
          ))}
        </nav>

        <div className="sidebar-spacer" />

        <SidebarIllustration />

        <div className="scope-card">
          <strong>MVP · Python / C++</strong>
          <span>Dữ liệu mã nguồn được xem là không đáng tin cậy.</span>
        </div>

        <div className="profile-card">
          <div className="avatar">LT</div>
          <div>
            <strong>Lê Việt Thiên</strong>
            <span>Administrator</span>
          </div>
        </div>
      </aside>
      {isOpen && <button className="sidebar-backdrop" aria-label="Đóng menu" type="button" onClick={onClose} />}
    </>
  );
}
