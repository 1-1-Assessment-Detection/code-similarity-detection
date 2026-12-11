import { useMemo, useState } from 'react';
import { isPending, listScans } from '../api/client';
import { useApiData } from '../api/useApiData';
import { EmptyState, ErrorNotice, LoadingState } from '../components/ApiStates';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import CreateScanPage from './CreateScanPage';
import { formatDateTime, formatDuration, formatScore, languageLabel, shortScanId } from '../utils/format';

const filters = [
  { id: 'all', label: 'Tất cả', matches: () => true },
  { id: 'done', label: 'Hoàn tất', matches: (scan) => scan.status === 'done' },
  { id: 'processing', label: 'Đang quét', matches: (scan) => isPending(scan.status) },
  { id: 'failed', label: 'Thất bại', matches: (scan) => scan.status === 'failed' },
];

const sourceLabels = { api: 'API Nhóm 1.2', upload: 'Upload ZIP' };

function ScanList() {
  const [filter, setFilter] = useState('all');
  const [query, setQuery] = useState('');
  const { data: scans, error, loading, reload } = useApiData(listScans, [], (list) => list.some((scan) => isPending(scan.status)));

  const filteredSessions = useMemo(() => {
    const matchesFilter = filters.find((item) => item.id === filter).matches;
    const normalizedQuery = query.trim().toLowerCase();
    return (scans ?? []).filter((scan) => matchesFilter(scan)
      && (!normalizedQuery || `${scan.scan_id} ${scan.assignment_id ?? ''}`.toLowerCase().includes(normalizedQuery)));
  }, [scans, filter, query]);

  const count = (predicate) => (scans ?? []).filter(predicate).length;

  return (
    <div className="page-stack">
      <section className="mini-metrics">
        <article><span className="mini-icon blue"><Icon name="scans" /></span><div><small>Tổng phiên</small><strong>{scans?.length ?? '—'}</strong></div><em>Gần nhất</em></article>
        <article><span className="mini-icon green"><Icon name="check" /></span><div><small>Đã hoàn tất</small><strong>{scans ? count((scan) => scan.status === 'done') : '—'}</strong></div><em>Có kết quả</em></article>
        <article><span className="mini-icon violet"><Icon name="clock" /></span><div><small>Đang xử lý</small><strong>{scans ? count((scan) => isPending(scan.status)) : '—'}</strong></div><em>Hàng đợi FIFO</em></article>
        <article><span className="mini-icon orange"><Icon name="alert" /></span><div><small>Thất bại</small><strong>{scans ? count((scan) => scan.status === 'failed') : '—'}</strong></div><em>Cần kiểm tra</em></article>
      </section>

      {error && <ErrorNotice error={error} onRetry={reload} />}

      <section className="panel table-panel">
        <div className="panel-heading table-heading">
          <div><span className="section-kicker">Dữ liệu từ backend</span><h2>Danh sách phiên quét</h2><p>Theo dõi tiến trình xử lý bất đồng bộ; trang tự cập nhật khi còn phiên đang chạy.</p></div>
          <a className="button primary" href="#/scans/new"><Icon name="plus" size={17} />Tạo phiên mới</a>
        </div>

        <div className="table-tools">
          <label className="search-field"><Icon name="search" size={18} /><input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm mã phiên hoặc bài tập" /></label>
          <div className="filter-tabs" aria-label="Lọc trạng thái">
            {filters.map((item) => <button className={filter === item.id ? 'active' : ''} type="button" key={item.id} onClick={() => setFilter(item.id)}>{item.label}</button>)}
          </div>
        </div>

        {loading && !scans ? <LoadingState /> : (
          <div className="responsive-table">
            <table>
              <thead><tr><th>Phiên quét</th><th>Bài tập</th><th>Bài nộp</th><th>Cặp tương đồng</th><th>Điểm cao nhất</th><th>Thời gian</th><th>Trạng thái</th><th><span className="sr-only">Thao tác</span></th></tr></thead>
              <tbody>
                {filteredSessions.map((scan) => (
                  <tr key={scan.scan_id}>
                    <td><strong className="mono-id" title={scan.scan_id}>{shortScanId(scan.scan_id)}</strong><small>{formatDateTime(scan.created_at)}</small></td>
                    <td><strong>{scan.assignment_id ?? '—'}</strong><small>{languageLabel(scan.language)} · {sourceLabels[scan.source] ?? scan.source}</small></td>
                    <td>{scan.submission_count}</td>
                    <td>{scan.status === 'done' ? scan.pair_count : '—'}</td>
                    <td>{formatScore(scan.max_similarity)}</td>
                    <td>{formatDuration(scan.started_at, scan.finished_at)}</td>
                    <td><span title={scan.error_message ?? undefined}><StatusBadge status={scan.status} /></span></td>
                    <td>{scan.status === 'done' && <a className="button ghost small" href={`#/ranking/${encodeURIComponent(scan.scan_id)}`}>Xem kết quả</a>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
            {scans && !filteredSessions.length && (
              <EmptyState title={scans.length ? 'Không tìm thấy phiên quét' : 'Chưa có phiên quét nào'}>
                {scans.length ? 'Thử thay đổi từ khóa hoặc bộ lọc trạng thái.' : 'Tạo phiên mới bằng cách tải lên tệp ZIP.'}
              </EmptyState>
            )}
          </div>
        )}

        {scans && <div className="table-footer"><span>Hiển thị {filteredSessions.length} / {scans.length} phiên gần nhất</span></div>}
      </section>
    </div>
  );
}

/** `#/scans` shows the list; `#/scans/new` replaces it with the form that creates a scan from a ZIP. */
export default function ScanSessionsPage({ params = [] }) {
  if (params[0] !== 'new') return <ScanList />;
  return (
    <div className="page-stack">
      <div><a className="button secondary small" href="#/scans">← Quay lại danh sách phiên quét</a></div>
      <CreateScanPage />
    </div>
  );
}
