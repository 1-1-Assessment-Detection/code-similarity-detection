import { useMemo, useState } from 'react';
import { getScan, isPending } from '../api/client';
import { useApiData } from '../api/useApiData';
import { EmptyState, ErrorNotice, LoadingState } from '../components/ApiStates';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { formatDateTime, formatScore, languageLabel, shortScanId } from '../utils/format';

const medalClasses = ['gold', 'silver', 'bronze'];
// Second, first, third: the winner stands in the middle of the podium.
const podiumOrder = [1, 0, 2];

const compareHref = (scanId, pairId) => `#/compare/${encodeURIComponent(scanId)}/${encodeURIComponent(pairId)}`;
const methodLabel = (pair) => (pair.ai_status === 'done' ? 'Cấu trúc + AI' : 'Cấu trúc (Lớp 1)');

function ScanProgress({ scan }) {
  if (scan.status === 'failed') {
    return <ErrorNotice error={{ message: `Phiên quét thất bại${scan.error_message ? `: ${scan.error_message}` : '.'}` }} />;
  }
  return (
    <section className="panel">
      <EmptyState icon="clock" title={scan.status === 'queued' ? 'Phiên quét đang chờ trong hàng đợi' : 'Đang phân tích bài nộp'}>
        {scan.submission_count} bài nộp · trang tự cập nhật khi có kết quả.
      </EmptyState>
    </section>
  );
}

export default function RankingPage({ params = [] }) {
  const [scanId] = params;
  const [query, setQuery] = useState('');
  const { data, error, loading, reload } = useApiData(
    () => (scanId ? getScan(scanId) : Promise.resolve(null)),
    [scanId],
    (detail) => detail !== null && isPending(detail.scan.status),
  );

  const rankedPairs = useMemo(() => {
    if (!data) return [];
    const students = new Map(data.submissions.map((submission) => [submission.submission_id, submission.student_id]));
    return data.pairs.map((pair, index) => ({
      ...pair,
      rank: index + 1,
      studentA: students.get(pair.submission_a_id) ?? pair.submission_a_id,
      studentB: students.get(pair.submission_b_id) ?? pair.submission_b_id,
    }));
  }, [data]);

  const visiblePairs = useMemo(() => {
    const normalizedQuery = query.trim().toLowerCase();
    if (!normalizedQuery) return rankedPairs;
    return rankedPairs.filter((pair) => [pair.studentA, pair.studentB, pair.submission_a_id, pair.submission_b_id]
      .some((value) => value.toLowerCase().includes(normalizedQuery)));
  }, [rankedPairs, query]);

  if (!scanId) {
    return (
      <section className="panel">
        <EmptyState icon="ranking" title="Chưa chọn phiên quét">
          Mở một phiên đã hoàn tất từ <a href="#/scans">danh sách phiên quét</a> để xem xếp hạng.
        </EmptyState>
      </section>
    );
  }

  if (!data) {
    return error ? <ErrorNotice error={error} onRetry={reload} /> : <LoadingState />;
  }

  const { scan } = data;
  return (
    <div className="page-stack">
      {error && <ErrorNotice error={error} onRetry={reload} />}

      <section className="ranking-hero">
        <div><span className="section-kicker" title={scan.scan_id}>{shortScanId(scan.scan_id)}</span><h2>{scan.assignment_id ?? 'Không có mã bài tập'}</h2><p>{scan.submission_count} bài nộp · {languageLabel(scan.language)} · {scan.status === 'done' ? `hoàn tất lúc ${formatDateTime(scan.finished_at)}` : <StatusBadge status={scan.status} />}</p></div>
        <div className="ranking-summary"><span><small>Cặp có điểm &gt; 0</small><strong>{scan.status === 'done' ? scan.pair_count : '—'}</strong></span><span><small>Bài nộp</small><strong>{scan.submission_count}</strong></span><span><small>Điểm cao nhất</small><strong>{formatScore(scan.max_similarity)}</strong></span></div>
      </section>

      {scan.status !== 'done' ? <ScanProgress scan={scan} /> : (
        <>
          {rankedPairs.length > 0 && (
            <section className="podium" aria-label="Ba cặp có điểm cao nhất">
              {podiumOrder.map((index) => rankedPairs[index]).filter(Boolean).map((pair) => (
                <a className={`podium-card ${pair.rank === 1 ? 'winner' : ''}`} key={pair.pair_id} href={compareHref(scan.scan_id, pair.pair_id)}>
                  <span className={`rank-medal ${medalClasses[pair.rank - 1]}`}>{pair.rank}</span>
                  <div className="podium-names"><strong>{pair.studentA}</strong><span>↔</span><strong>{pair.studentB}</strong></div>
                  <small className="podium-submissions">{pair.submission_a_id} ↔ {pair.submission_b_id}</small>
                  <div className="score-ring" style={{ '--score': pair.similarity }}><span>{formatScore(pair.similarity)}</span></div>
                  <StatusBadge status={pair.risk_level ?? 'unrated'} />
                </a>
              ))}
            </section>
          )}

          <section className="panel table-panel">
            <div className="panel-heading table-heading">
              <div><span className="section-kicker">Xếp theo điểm giảm dần</span><h2>Tất cả cặp tương đồng</h2></div>
            </div>
            <div className="table-tools">
              <label className="search-field"><Icon name="search" size={18} /><input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Tìm mã sinh viên hoặc bài nộp" /></label>
            </div>
            <div className="responsive-table">
              <table className="ranking-table">
                <thead><tr><th>Hạng</th><th>Cặp bài nộp</th><th>Độ tương đồng</th><th>Mức rủi ro</th><th>Phương pháp</th><th><span className="sr-only">Thao tác</span></th></tr></thead>
                <tbody>{visiblePairs.map((pair) => <tr key={pair.pair_id}>
                  <td><span className={`table-rank ${pair.rank <= 3 ? medalClasses[pair.rank - 1] : ''}`}>{pair.rank}</span></td>
                  <td><div className="student-pair"><div><strong>{pair.studentA}</strong><small>{pair.submission_a_id}</small></div><span>+</span><div><strong>{pair.studentB}</strong><small>{pair.submission_b_id}</small></div></div></td>
                  <td><div className="score-cell"><strong>{formatScore(pair.similarity)}</strong><span><i style={{ width: `${pair.similarity}%` }} /></span></div></td>
                  <td><StatusBadge status={pair.risk_level ?? 'unrated'} /></td>
                  <td><span className="method-label">{methodLabel(pair)}</span></td>
                  <td><a className="button ghost small" href={compareHref(scan.scan_id, pair.pair_id)}>So sánh</a></td>
                </tr>)}</tbody>
              </table>
              {!visiblePairs.length && (
                <EmptyState title={rankedPairs.length ? 'Không có cặp phù hợp' : 'Không có cặp tương đồng'}>
                  {rankedPairs.length ? 'Thử từ khóa khác.' : 'Không cặp bài nào có đoạn mã trùng sau khi loại code khung.'}
                </EmptyState>
              )}
            </div>
            {scan.pair_count > rankedPairs.length && <div className="table-footer"><span>Hiển thị {rankedPairs.length} cặp điểm cao nhất / {scan.pair_count} cặp</span></div>}
          </section>
        </>
      )}
    </div>
  );
}
