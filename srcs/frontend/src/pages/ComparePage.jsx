import { useState } from 'react';
import Icon from '../components/Icon';
import StatusBadge from '../components/StatusBadge';
import { codeSamples } from '../data/mockData';

const matchedLines = new Set([1, 2, 3, 4, 5, 6, 7, 8]);

function CodePanel({ title, submissionId, studentId, lines, side }) {
  return (
    <article className="code-panel">
      <header><div className="code-avatar">{side === 'left' ? 'NA' : 'TB'}</div><div><strong>{title}</strong><span>{submissionId} · {studentId}</span></div><button className="icon-button" type="button" aria-label={`Tùy chọn ${submissionId}`}><Icon name="dots" /></button></header>
      <div className="code-toolbar"><span>solution.py</span><small>{lines.length} dòng</small></div>
      <pre className="code-view" aria-label={`Mã nguồn ${title}`}>
        {lines.map((line, index) => <span className={matchedLines.has(index + 1) ? 'matched' : ''} key={`${side}-${index}`}><i>{index + 1}</i><code>{line || ' '}</code></span>)}
      </pre>
      <footer><span className="match-swatch" />8 dòng được đánh dấu tương đồng</footer>
    </article>
  );
}

export default function ComparePage() {
  const [wrapLines, setWrapLines] = useState(false);
  return (
    <div className="page-stack compare-page">
      <section className="compare-selector">
        <div className="pair-select"><span>Bài nộp A</span><button type="button"><i>NA</i><div><strong>Nguyễn Minh Anh</strong><small>SUB-001 · solution.py</small></div><Icon name="chevron" size={16} /></button></div>
        <button className="swap-button" type="button" aria-label="Đổi vị trí hai bài"><Icon name="swap" size={19} /></button>
        <div className="pair-select"><span>Bài nộp B</span><button type="button"><i>TB</i><div><strong>Trần Quốc Bảo</strong><small>SUB-014 · solution.py</small></div><Icon name="chevron" size={16} /></button></div>
        <div className="overall-score"><div className="score-ring large" style={{ '--score': 94.8 }}><span>94,8%</span></div><div><small>Độ tương đồng</small><StatusBadge status="high" /></div></div>
      </section>

      <section className="comparison-toolbar">
        <div><span className="legend-swatch" />Đoạn mã tương đồng</div>
        <div className="toolbar-actions"><label className="check-control"><input type="checkbox" checked={wrapLines} onChange={(event) => setWrapLines(event.target.checked)} />Xuống dòng tự động</label><button className="icon-button bordered" type="button" aria-label="Phóng to"><Icon name="zoom" size={17} /></button><button className="button secondary small" type="button"><Icon name="download" size={16} />Tải báo cáo</button></div>
      </section>

      <div className={`code-comparison ${wrapLines ? 'wrap-lines' : ''}`}>
        <CodePanel title="Nguyễn Minh Anh" submissionId="SUB-001" studentId="SV01" lines={codeSamples.left} side="left" />
        <CodePanel title="Trần Quốc Bảo" submissionId="SUB-014" studentId="SV14" lines={codeSamples.right} side="right" />
      </div>

      <section className="analysis-grid">
        <article className="panel ai-explanation"><div className="panel-heading compact"><div><span className="section-kicker">AI Harness · dữ liệu minh họa</span><h2>Nhận định phân tích</h2></div><StatusBadge status="high" /></div><p>Hai bài sử dụng cùng cấu trúc Quick Sort dạng chia danh sách thành ba nhóm quanh phần tử chốt. Tên hàm, tên biến và cách nhận đầu vào đã được đổi, nhưng thứ tự điều kiện cùng cách ghép kết quả gần như giữ nguyên.</p><div className="evidence-tags"><span>Dòng 1–8</span><span>Đổi tên biến</span><span>Giữ nguyên cấu trúc</span></div></article>
        <article className="panel evidence-panel"><div className="panel-heading compact"><div><span className="section-kicker">Bằng chứng</span><h2>Tín hiệu hệ thống</h2></div></div><dl><div><dt>Cấu trúc cú pháp</dt><dd>96%</dd></div><div><dt>Dấu vân tay token</dt><dd>92%</dd></div><div><dt>Code khung đã loại</dt><dd>3 dòng</dd></div><div><dt>Tọa độ hợp lệ</dt><dd className="success-text">Đã kiểm tra</dd></div></dl></article>
      </section>
    </div>
  );
}
