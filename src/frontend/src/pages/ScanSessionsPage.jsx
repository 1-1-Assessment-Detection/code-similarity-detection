import { useMemo, useState } from 'react';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { scanSessions } from '../data/mockData';

const filters = [
  { id: 'all', label: 'Tất cả' },
  { id: 'completed', label: 'Hoàn tất' },
  { id: 'processing', label: 'Đang quét' },
  { id: 'failed', label: 'Thất bại' },
];

export default function ScanSessionsPage() {
  const [filter, setFilter] = useState('all');
  const [query, setQuery] = useState('');

  const filteredSessions = useMemo(() => scanSessions.filter((scan) => {
    const matchesFilter = filter === 'all' || scan.status === filter;
    const normalizedQuery = query.trim().toLowerCase();
    const matchesQuery = !normalizedQuery || `${scan.id} ${scan.assignment}`.toLowerCase().includes(normalizedQuery);
    return matchesFilter && matchesQuery;
  }), [filter, query]);

  return (
    <div className="page-stack">
      <section className="mini-metrics">
        <article><span className="mini-icon blue"><Icon name="scans" /></span><div><small>Tổng phiên</small><strong>18</strong></div><em>Tháng này</em></article>
        <article><span className="mini-icon green"><Icon name="check" /></span><div><small>Đã hoàn tất</small><strong>15</strong></div><em>83,3%</em></article>
        <article><span className="mini-icon violet"><Icon name="clock" /></span><div><small>Đang xử lý</small><strong>2</strong></div><em>Hàng đợi hoạt động</em></article>
        <article><span className="mini-icon orange"><Icon name="alert" /></span><div><small>Cần chú ý</small><strong>1</strong></div><em>Kiểm tra đầu vào</em></article>
      </section>

      <section className="panel table-panel">
        <div className="panel-heading table-heading">
          <div><span className="section-kicker">Dữ liệu minh họa</span><h2>Danh sách phiên quét</h2><p>Theo dõi tiến trình xử lý bất đồng bộ.</p></div>
          <a className="button primary" href="#/create-scan"><Icon name="plus" size={17} />Tạo phiên mới</a>
        </div>

        <div className="table-tools">
          <label className="search-field"><Icon name="search" size={18} /><input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm mã phiên hoặc bài tập" /></label>
          <div className="filter-tabs" aria-label="Lọc trạng thái">
            {filters.map((item) => <button className={filter === item.id ? 'active' : ''} type="button" key={item.id} onClick={() => setFilter(item.id)}>{item.label}</button>)}
          </div>
          <button className="icon-button bordered" type="button" aria-label="Tùy chọn lọc"><Icon name="filter" size={18} /></button>
        </div>

        <div className="responsive-table">
          <table>
            <thead><tr><th>Phiên quét</th><th>Bài tập</th><th>Bài nộp</th><th>Cặp nghi vấn</th><th>Thời gian</th><th>Trạng thái</th><th><span className="sr-only">Thao tác</span></th></tr></thead>
            <tbody>
              {filteredSessions.map((scan) => (
                <tr key={scan.id}>
                  <td><strong className="mono-id">{scan.id}</strong><small>{scan.createdAt}</small></td>
                  <td><strong>{scan.assignment}</strong><small>{scan.language}</small></td>
                  <td>{scan.submissions}</td>
                  <td><span className={scan.suspiciousPairs > 7 ? 'danger-value' : ''}>{scan.suspiciousPairs || '—'}</span></td>
                  <td>{scan.duration}</td>
                  <td><StatusBadge status={scan.status} /></td>
                  <td><button className="icon-button" type="button" aria-label={`Tùy chọn ${scan.id}`}><Icon name="dots" size={19} /></button></td>
                </tr>
              ))}
            </tbody>
          </table>
          {!filteredSessions.length && <div className="empty-state"><Icon name="search" size={28} /><strong>Không tìm thấy phiên quét</strong><span>Thử thay đổi từ khóa hoặc bộ lọc trạng thái.</span></div>}
        </div>

        <div className="table-footer"><span>Hiển thị {filteredSessions.length} / {scanSessions.length} phiên minh họa</span><div><button disabled type="button">Trước</button><button className="active" type="button">1</button><button disabled type="button">Sau</button></div></div>
      </section>
    </div>
  );
}
