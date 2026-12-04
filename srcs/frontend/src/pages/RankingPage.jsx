import { useMemo, useState } from 'react';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { rankedPairs } from '../data/mockData';

const medalClasses = ['gold', 'silver', 'bronze'];

export default function RankingPage() {
  const [riskFilter, setRiskFilter] = useState('all');
  const visiblePairs = useMemo(() => riskFilter === 'all' ? rankedPairs : rankedPairs.filter((pair) => pair.risk === riskFilter), [riskFilter]);

  return (
    <div className="page-stack">
      <section className="ranking-hero">
        <div><span className="section-kicker">SCAN-26018</span><h2>BT01 — Thuật toán sắp xếp</h2><p>24 bài nộp · Python · hoàn tất lúc 09:42, 01/12/2026</p></div>
        <div className="ranking-summary"><span><small>Cặp đã phân tích</small><strong>276</strong></span><span><small>Cần xem xét</small><strong>8</strong></span><span><small>Điểm cao nhất</small><strong>94,8%</strong></span></div>
      </section>

      <section className="podium" aria-label="Ba cặp có điểm cao nhất">
        {[rankedPairs[1], rankedPairs[0], rankedPairs[2]].map((pair, index) => {
          const medalIndex = pair.rank - 1;
          return (
            <article className={`podium-card ${pair.rank === 1 ? 'winner' : ''}`} key={pair.rank}>
              <span className={`rank-medal ${medalClasses[medalIndex]}`}>{pair.rank}</span>
              <div className="podium-names"><strong>{pair.studentA}</strong><span>↔</span><strong>{pair.studentB}</strong></div>
              <small className="podium-submissions">{pair.submissionA} ↔ {pair.submissionB}</small>
              <div className="score-ring" style={{ '--score': pair.score }}><span>{pair.score}%</span></div>
              <StatusBadge status={pair.risk} />
            </article>
          );
        })}
      </section>

      <section className="panel table-panel">
        <div className="panel-heading table-heading">
          <div><span className="section-kicker">Xếp theo điểm giảm dần</span><h2>Tất cả cặp tương đồng</h2></div>
          <button className="button secondary" type="button"><Icon name="download" size={17} />Xuất báo cáo</button>
        </div>
        <div className="table-tools">
          <div className="filter-tabs">
            {[['all', 'Tất cả'], ['high', 'Rủi ro cao'], ['medium', 'Trung bình'], ['low', 'Rủi ro thấp']].map(([value, label]) => <button key={value} className={riskFilter === value ? 'active' : ''} type="button" onClick={() => setRiskFilter(value)}>{label}</button>)}
          </div>
          <label className="compact-select"><span>Sắp xếp</span><select defaultValue="score"><option value="score">Điểm cao nhất</option><option value="risk">Mức rủi ro</option></select></label>
        </div>
        <div className="responsive-table">
          <table className="ranking-table">
            <thead><tr><th>Hạng</th><th>Cặp bài nộp</th><th>Độ tương đồng</th><th>Mức rủi ro</th><th>Phương pháp</th><th><span className="sr-only">Thao tác</span></th></tr></thead>
            <tbody>{visiblePairs.map((pair) => <tr key={pair.rank}>
              <td><span className={`table-rank ${pair.rank <= 3 ? medalClasses[pair.rank - 1] : ''}`}>{pair.rank}</span></td>
              <td><div className="student-pair"><div><strong>{pair.studentA}</strong><small>{pair.submissionA}</small></div><span>+</span><div><strong>{pair.studentB}</strong><small>{pair.submissionB}</small></div></div></td>
              <td><div className="score-cell"><strong>{pair.score}%</strong><span><i style={{ width: `${pair.score}%` }} /></span></div></td>
              <td><StatusBadge status={pair.risk} /></td>
              <td><span className="method-label">{pair.method}</span></td>
              <td><a className="button ghost small" href="#/compare">So sánh</a></td>
            </tr>)}</tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
