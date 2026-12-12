import { useState } from 'react'
import { pairs, type Risk } from '../mockData'

const risk: Record<Risk, { label: string; bg: string; fg: string; bar: string }> = {
  high: { label: 'Cao', bg: 'var(--primary-soft)', fg: 'var(--primary-dark)', bar: 'var(--primary)' },
  medium: { label: 'Trung bình', bg: 'var(--warn-soft)', fg: 'var(--warn-text)', bar: 'var(--warn)' },
  low: { label: 'Thấp', bg: 'var(--ok-soft)', fg: 'var(--ok-text)', bar: 'var(--ok)' },
}

export default function ResultPage({ onBack }: { onBack: () => void }) {
  const [tab, setTab] = useState<'rank' | 'graph'>('rank')
  const sorted = [...pairs].sort((x, y) => y.similarity - x.similarity)
  const highCount = pairs.filter((p) => p.risk === 'high').length

  return (
    <main className="main wide">
      <div className="head">
        <a className="back" onClick={onBack}>← Quay lại danh sách lượt quét</a>
        <h1>Kết quả quét · BTGK</h1>
        <p className="meta">scan_2026_001 · Python · 13:42 10/12/2026 · Hoàn tất</p>
      </div>

      <div className="stats">
        <Stat k="Số bài nộp" v="10" />
        <Stat k="Số cặp đã so" v="45" />
        <Stat k="Cặp rủi ro cao" v={String(highCount)} danger />
        <Stat k="Tương đồng cao nhất" v={`${sorted[0].similarity}%`} />
      </div>

      <div className="bar">
        <div className="seg">
          <button className={tab === 'rank' ? 'on' : ''} onClick={() => setTab('rank')}>Bảng xếp hạng</button>
          <button className={tab === 'graph' ? 'on' : ''} onClick={() => setTab('graph')}>Sơ đồ nhóm</button>
        </div>
        <span className="meta">{pairs.length} cặp đáng chú ý, xếp theo độ tương đồng giảm dần</span>
      </div>

      {tab === 'rank' ? (
        <div className="card">
          <table>
            <thead>
              <tr><th>#</th><th>Bài A</th><th>Bài B</th><th>Tương đồng</th><th>Mức rủi ro</th><th>Nhận xét của AI</th><th>Chi tiết</th></tr>
            </thead>
            <tbody>
              {sorted.map((p, i) => {
                const r = risk[p.risk]
                return (
                  <tr key={p.a.submissionId}>
                    <td>{i + 1}</td>
                    <td><span className="strong">{p.a.studentId}</span><span className="sub">{p.a.submissionId}</span></td>
                    <td><span className="strong">{p.b.studentId}</span><span className="sub">{p.b.submissionId}</span></td>
                    <td>
                      <div className="pct">{p.similarity.toFixed(1)}%</div>
                      <div className="track"><div className="fill" style={{ width: `${p.similarity}%`, background: r.bar }} /></div>
                    </td>
                    <td><span className="tag" style={{ background: r.bg, color: r.fg }}>{r.label}</span></td>
                    <td className="ai">{p.aiExplanation ?? '—'}</td>
                    <td><a>So sánh</a></td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      ) : (
        // TODO: chưa có thiết kế Figma cho "Sơ đồ nhóm"
        <div className="card placeholder">Sơ đồ nhóm — chưa có thiết kế.</div>
      )}
    </main>
  )
}

function Stat({ k, v, danger }: { k: string; v: string; danger?: boolean }) {
  return (
    <div className="stat">
      <span className="k">{k}</span>
      <span className={`v${danger ? ' danger' : ''}`}>{v}</span>
    </div>
  )
}
