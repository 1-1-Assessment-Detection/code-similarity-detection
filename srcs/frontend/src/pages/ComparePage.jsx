import { useMemo, useState } from 'react';
import { getPair } from '../api/client';
import { useApiData } from '../api/useApiData';
import { EmptyState, ErrorNotice, LoadingState } from '../components/ApiStates';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { formatScore, initials } from '../utils/format';

/** Line numbers (1-based) covered by the given inclusive ranges. */
function coveredLines(ranges) {
  const lines = new Set();
  for (const [from, to] of ranges) {
    for (let line = from; line <= to; line += 1) lines.add(line);
  }
  return lines;
}

function toSide(submission, ranges) {
  return { ...submission, lines: submission.source_code.split(/\r?\n/), matched: coveredLines(ranges) };
}

function CodePanel({ side }) {
  return (
    <article className="code-panel">
      <header><div className="code-avatar">{initials(side.student_id)}</div><div><strong>{side.student_id}</strong><span>{side.submission_id}</span></div></header>
      <div className="code-toolbar"><span>{side.submission_id}</span><small>{side.line_count} dòng</small></div>
      <pre className="code-view" aria-label={`Mã nguồn ${side.submission_id}`}>
        {side.lines.map((line, index) => <span className={side.matched.has(index + 1) ? 'matched' : ''} key={index}><i>{index + 1}</i><code>{line || ' '}</code></span>)}
      </pre>
      <footer><span className="match-swatch" />{side.matched.size} dòng được đánh dấu tương đồng</footer>
    </article>
  );
}

function SubmissionLabel({ title, side }) {
  return <div className="pair-select"><span>{title}</span><div className="pair-select-value"><i>{initials(side.student_id)}</i><div><strong>{side.student_id}</strong><small>{side.submission_id}</small></div></div></div>;
}

export default function ComparePage({ params = [] }) {
  const [scanId, pairId] = params;
  const [wrapLines, setWrapLines] = useState(false);
  const [swapped, setSwapped] = useState(false);
  const { data: pair, error, reload } = useApiData(
    () => (scanId && pairId ? getPair(scanId, pairId) : Promise.resolve(null)),
    [scanId, pairId],
  );

  const sides = useMemo(() => {
    if (!pair) return null;
    const left = toSide(pair.submission_a, pair.segments.map((segment) => [segment.a_from, segment.a_to]));
    const right = toSide(pair.submission_b, pair.segments.map((segment) => [segment.b_from, segment.b_to]));
    return swapped ? [right, left] : [left, right];
  }, [pair, swapped]);

  if (!scanId || !pairId) {
    return (
      <section className="panel">
        <EmptyState icon="compare" title="Chưa chọn cặp bài nộp">
          Chọn nút “So sánh” trên <a href="#/ranking">bảng xếp hạng</a> của một phiên quét.
        </EmptyState>
      </section>
    );
  }

  if (!pair) {
    return error ? <ErrorNotice error={error} onRetry={reload} /> : <LoadingState />;
  }

  const [left, right] = sides;
  const risk = pair.risk_level ?? 'unrated';
  return (
    <div className="page-stack compare-page">
      <section className="compare-selector">
        <SubmissionLabel title="Bài nộp A" side={left} />
        <button className="swap-button" type="button" aria-label="Đổi vị trí hai bài" onClick={() => setSwapped((value) => !value)}><Icon name="swap" size={19} /></button>
        <SubmissionLabel title="Bài nộp B" side={right} />
        <div className="overall-score"><div className="score-ring large" style={{ '--score': pair.similarity }}><span>{formatScore(pair.similarity)}</span></div><div><small>Độ tương đồng</small><StatusBadge status={risk} /></div></div>
      </section>

      <section className="comparison-toolbar">
        <div><span className="legend-swatch" />Đoạn mã tương đồng</div>
        <div className="toolbar-actions">
          <label className="check-control"><input type="checkbox" checked={wrapLines} onChange={(event) => setWrapLines(event.target.checked)} />Xuống dòng tự động</label>
          <a className="button secondary small" href={`#/ranking/${encodeURIComponent(pair.scan_id)}`}>Về bảng xếp hạng</a>
        </div>
      </section>

      <div className={`code-comparison ${wrapLines ? 'wrap-lines' : ''}`}>
        <CodePanel side={left} />
        <CodePanel side={right} />
      </div>

      <section className="analysis-grid">
        <article className="panel ai-explanation">
          <div className="panel-heading compact"><div><span className="section-kicker">AI Harness</span><h2>Nhận định phân tích</h2></div><StatusBadge status={risk} /></div>
          <p>{pair.ai_explanation ?? 'Chưa có phân tích AI cho cặp này. Backend hiện chỉ chạy bộ lọc cấu trúc (Lớp 1); AI Harness chưa được tích hợp vào luồng quét.'}</p>
          <div className="evidence-tags">{pair.segments.map((segment, index) => {
            const [a, b] = swapped ? [[segment.b_from, segment.b_to], [segment.a_from, segment.a_to]] : [[segment.a_from, segment.a_to], [segment.b_from, segment.b_to]];
            return <span key={index}>A {a[0]}–{a[1]} ↔ B {b[0]}–{b[1]}</span>;
          })}</div>
        </article>
        <article className="panel evidence-panel">
          <div className="panel-heading compact"><div><span className="section-kicker">Bằng chứng</span><h2>Tín hiệu hệ thống</h2></div></div>
          <dl>
            <div><dt>Điểm cấu trúc (Lớp 1)</dt><dd>{formatScore(pair.similarity)}</dd></div>
            <div><dt>Số đoạn trùng</dt><dd>{pair.segments.length}</dd></div>
            <div><dt>Dòng trùng ở A</dt><dd>{left.matched.size} / {left.line_count}</dd></div>
            <div><dt>Dòng trùng ở B</dt><dd>{right.matched.size} / {right.line_count}</dd></div>
          </dl>
        </article>
      </section>
    </div>
  );
}
