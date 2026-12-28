import { useEffect, useState } from 'react'
import { getCompare, getReport, type CompareResult, type ReportItem, type Span } from '../api'

interface Props { scanId: string; submissionId: string; onFull: () => void }

const risk = {
  low: { label: 'Thấp', color: 'var(--ok-text)', bg: '#fff' },
  medium: { label: 'Cần xem', color: 'var(--warn-text)', bg: 'var(--warn-soft)' },
  high: { label: 'Cao', color: '#dc2626', bg: '#fef2f2' },
}

export default function ReportPage({ scanId, submissionId, onFull }: Props) {
  const [items, setItems] = useState<ReportItem[] | null>(null)
  const [compare, setCompare] = useState<CompareResult | null>(null)
  const [status, setStatus] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    getReport(scanId).then(async (r) => {
      setStatus(r.status)
      if (r.status !== 'done') return
      const list = r.results ?? []
      setItems(list)
      const me = list.find((i) => i.submission_id === submissionId)
      if (me?.matched_with_submission_id) setCompare(await getCompare(scanId, submissionId, me.matched_with_submission_id))
    }).catch((e: Error) => setError(e.message))
  }, [scanId, submissionId])

  if (error) return <main className="main"><p className="error">{error}</p></main>
  if (!items) return <main className="main"><p className="meta">{status && status !== 'done' ? 'Lượt quét chưa hoàn tất, vui lòng quay lại sau.' : 'Đang tải báo cáo...'}</p></main>

  const me = items.find((i) => i.submission_id === submissionId)
  if (!me) return <main className="main"><p className="error">Không tìm thấy bài nộp '{submissionId}' trong lượt quét này.</p></main>
  const other = items.find((i) => i.submission_id === me.matched_with_submission_id)
  const r = risk[me.risk_level]
  const flagged = items.filter((i) => i.risk_level === 'high').length
  const top = Math.max(...items.map((i) => i.max_similarity))

  return (
    <main className="rp">
      <div className="rp-head">
        <h1>Báo cáo quét trùng lặp · {scanId}</h1>
        <p>Trạng thái: Hoàn tất · {flagged} bài nộp được đánh dấu nguy cơ cao</p>
      </div>

      <div className="rp-cards">
        <Card k="Mã quét" v={scanId} small />
        <Card k="Số bài nộp có kết quả" v={String(items.length)} />
        <Card k="Mức giống nhau cao nhất" v={`${fmtPct(top)}%`} color="#dc2626" />
        <Card k="Mức nghi vấn" v={r.label} color={r.color} bg={r.bg} />
      </div>

      <div className="rp-compare">
        <Pane label="BÀI NỘP" item={me} other={other} lines={linesOf(compare?.a)} code={compare?.a.code} />
        {other && <Pane label="BÀI ĐƯỢC ĐỐI CHIẾU" item={other} other={me} lines={linesOf(compare?.b)} code={compare?.b.code} />}
      </div>
      {!other && <p className="meta">Bài này không có đoạn trùng với bài nào khác.</p>}

      <div className="rp-box rp-ai">
        <span className="rp-k">Giải thích của AI</span>
        <p>{me.ai_explanation}</p>
        <a onClick={onFull}>Xem báo cáo đầy đủ → reports/{scanId}/{submissionId}</a>
      </div>
    </main>
  )
}

const fmtPct = (n: number) => n.toLocaleString('vi-VN', { maximumFractionDigits: 1 })

// Ưu tiên dòng AI chỉ ra cho khớp với lời giải thích; AI chưa chấm thì dùng đoạn trùng của thuật toán
const linesOf = (file?: CompareResult['a']): [number, number][] =>
  file?.ai_lines?.map((r) => [r.from_line, r.to_line]) ?? lineRanges(file?.segments ?? [])

// Đoạn kết thúc ở cột 0 thì dòng cuối thực ra là dòng trước đó
function lineRanges(spans: Span[]): [number, number][] {
  return spans.map((s) => [s.start_line, s.end_column === 0 && s.end_line > s.start_line ? s.end_line - 1 : s.end_line])
}

function Card({ k, v, small, color, bg }: { k: string; v: string; small?: boolean; color?: string; bg?: string }) {
  return (
    <div className="rp-card" style={{ background: bg }}>
      <span className="rp-k">{k}</span>
      <span className="rp-v" style={{ color, fontSize: small ? 20 : 28 }}>{v}</span>
    </div>
  )
}

function Pane({ label, item, other, lines: ranges, code }: {
  label: string; item: ReportItem; other?: ReportItem; lines: [number, number][]; code?: string
}) {
  const hit = (n: number) => ranges.some(([a, b]) => n >= a && n <= b)
  return (
    <div className="rp-box">
      <span className="rp-k rp-label">{label} · {item.submission_id}</span>
      <h2>Sinh viên {item.student_id}</h2>
      <p className="rp-red">Dòng trùng: {ranges.length ? ranges.map(([a, b]) => (a === b ? a : `${a} – ${b}`)).join(', ') : '—'}</p>
      {other && <p>Giống nhất với {other.submission_id} ({other.student_id})</p>}
      <div className="rp-code">
        {code?.split('\n').map((t, i) => (
          <div key={i} className={hit(i + 1) ? 'hit' : ''}>{`${i + 1}  ${t.replace(/\r$/, '')}`}</div>
        ))}
      </div>
    </div>
  )
}
