import { Fragment, useState } from 'react'
import { formatTime, REVIEW_THRESHOLD, riskOf, type Pair, type Risk } from '../api'
import AiNote from '../components/AiNote'
import useScan from '../useScan'

const risk: Record<Risk, { label: string; bg: string; fg: string; bar: string }> = {
  critical: { label: 'Rất cao', bg: 'var(--primary)', fg: '#fff', bar: 'var(--primary-dark)' },
  high: { label: 'Cao', bg: 'var(--primary-soft)', fg: 'var(--primary-dark)', bar: 'var(--primary)' },
  review: { label: 'Cần xem', bg: 'var(--warn-soft)', fg: 'var(--warn-text)', bar: 'var(--warn)' },
}

interface Props { scanId: string; onBack: () => void; onCompare: (pair: Pair) => void }

export default function ResultPage({ scanId, onBack, onCompare }: Props) {
  const [tab, setTab] = useState<'rank' | 'graph'>('rank')
  const { scan, error } = useScan(scanId)

  if (error && !scan) return <main className="main"><p className="error">{error}</p><a onClick={onBack}>← Quay lại</a></main>
  if (!scan) return <main className="main"><p className="meta">Đang tải kết quả...</p></main>

  const pairs = [...scan.pairs].sort((x, y) => y.similarity - x.similarity)
  const valid = scan.submission_count - scan.skipped.length
  const compared = (valid * (valid - 1)) / 2
  const highCount = pairs.filter((p) => riskOf(p.similarity) !== 'review').length

  return (
    <main className="main wide">
      <div className="head">
        <a className="back" onClick={onBack}>← Quay lại danh sách lượt quét</a>
        <h1>Kết quả quét · {scan.name || scan.scan_id}</h1>
        <p className="meta">{scan.scan_id} · {scan.language} · {formatTime(scan.created_at)} · {scan.status === 'done' ? 'Hoàn tất' : scan.status}</p>
      </div>

      <div className="stats">
        <Stat k="Số bài nộp" v={String(scan.submission_count)} />
        <Stat k="Số cặp đã so" v={String(compared)} />
        <Stat k="Cặp nghi vấn cao" v={String(highCount)} danger />
        <Stat k="Tương đồng cao nhất" v={pairs.length ? `${pairs[0].similarity.toFixed(1)}%` : '—'} />
      </div>

      {scan.ai_pending > 0 && (
        <div className="notice">AI đang đánh giá {scan.ai_pending} cặp, kết quả tự hiện khi xong.</div>
      )}
      {scan.identical_groups.length > 0 && (
        <div className="notice">
          <strong>Nhóm bài giống hệt nhau:</strong>
          {scan.identical_groups.map((g, i) => (
            <div key={i}>{g.submissions.join(', ')} <span className="meta">({g.kind === 'exact' ? 'giống hoàn toàn' : 'chỉ đổi tên biến/hàm'})</span></div>
          ))}
        </div>
      )}
      {scan.warnings.length > 0 && (
        <div className="notice warn">{scan.warnings.map((w, i) => <div key={i}>{w}</div>)}</div>
      )}

      <div className="bar">
        <div className="seg">
          <button className={tab === 'rank' ? 'on' : ''} onClick={() => setTab('rank')}>Bảng xếp hạng</button>
          <button className={tab === 'graph' ? 'on' : ''} onClick={() => setTab('graph')}>Sơ đồ nhóm</button>
        </div>
        <span className="meta">{pairs.length} cặp từ {REVIEW_THRESHOLD}% trở lên, xếp theo độ tương đồng giảm dần</span>
      </div>

      {tab === 'rank' ? (
        <div className="card">
          <table>
            <thead>
              <tr><th>#</th><th>Bài A</th><th>Bài B</th><th>Tương đồng</th><th>Mức nghi vấn</th><th>Chi tiết</th></tr>
            </thead>
            <tbody>
              {pairs.map((p, i) => {
                const r = risk[riskOf(p.similarity)]
                return (
                  <Fragment key={`${p.submission_a}|${p.submission_b}`}>
                  <tr>
                    <td>{i + 1}</td>
                    <td><span className="strong">{p.submission_a}</span></td>
                    <td><span className="strong">{p.submission_b}</span></td>
                    <td>
                      <div className="pct">{p.similarity.toFixed(1)}%</div>
                      <div className="track"><div className="fill" style={{ width: `${p.similarity}%`, background: r.bar }} /></div>
                    </td>
                    <td><span className="tag" style={{ background: r.bg, color: r.fg }}>{r.label}</span></td>
                    <td><a onClick={() => onCompare(p)}>So sánh</a></td>
                  </tr>
                  {p.ai_status !== 'skipped' && (
                    <tr><td /><td colSpan={5}><AiNote pair={p} /></td></tr>
                  )}
                  </Fragment>
                )
              })}
              {pairs.length === 0 && <tr><td colSpan={6} className="empty">Không có cặp nào từ {REVIEW_THRESHOLD}% trở lên.</td></tr>}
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
