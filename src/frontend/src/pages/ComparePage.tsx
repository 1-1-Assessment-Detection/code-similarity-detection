import { useEffect, useState } from 'react'
import { getCompare, type CompareResult, type Pair, type Span } from '../api'
import AiNote from '../components/AiNote'
import useScan from '../useScan'

interface Props { scanId: string; pair: Pair; onBack: () => void }

export default function ComparePage({ scanId, pair, onBack }: Props) {
  const [data, setData] = useState<CompareResult | null>(null)
  const [error, setError] = useState('')
  // Cặp truyền sang có thể được lưu lúc AI chưa chấm xong, nên lấy lại bản mới nhất
  const { scan } = useScan(scanId)
  const current = scan?.pairs.find((p) => p.submission_a === pair.submission_a && p.submission_b === pair.submission_b)

  useEffect(() => {
    getCompare(scanId, pair.submission_a, pair.submission_b).then(setData).catch((e: Error) => setError(e.message))
  }, [scanId, pair])

  return (
    <main className="main wide">
      <div className="head">
        <a className="back" onClick={onBack}>← Quay lại kết quả</a>
        <h1>So sánh · {(data?.similarity ?? pair.similarity).toFixed(1)}% tương đồng</h1>
        <p className="meta">Hiển thị code đã bỏ template và comment (các dòng trống là phần đã loại, số dòng giữ nguyên như bài gốc). Phần tô nền là đoạn nghi trùng theo tọa độ API trả về.</p>
      </div>
      {error && <p className="error">{error}</p>}
      {current && current.ai_status !== 'skipped' && <div className="card pane"><AiNote pair={current} /></div>}
      {!data && !error && <p className="meta">Đang tải kết quả...</p>}
      {data && (
        <>
          <div className="panes">
            <SegmentList title={`Đoạn nghi trùng trong ${data.a.name}`} spans={(data.a.segments ?? [])} />
            <SegmentList title={`Đoạn nghi trùng trong ${data.b.name}`} spans={(data.b.segments ?? [])} />
          </div>
          <div className="panes">
            <CodePane title={data.a.name} code={data.a.code} spans={(data.a.segments ?? [])} />
            <CodePane title={data.b.name} code={data.b.code} spans={(data.b.segments ?? [])} />
          </div>
        </>
      )}
    </main>
  )
}

const fmt = (s: Span) => `dòng ${s.start_line}:${s.start_column} → dòng ${s.end_line}:${s.end_column}`

// Đổi các đoạn (dòng bắt đầu từ 1, cột từ 0) thành khoảng cột được tô trên từng dòng
function rangesByLine(spans: Span[], lines: string[]): Map<number, [number, number][]> {
  const map = new Map<number, [number, number][]>()
  for (const s of spans) {
    for (let line = s.start_line; line <= s.end_line; line++) {
      const from = line === s.start_line ? s.start_column : 0
      const to = line === s.end_line ? s.end_column : (lines[line - 1]?.length ?? 0)
      if (to > from) map.set(line, [...(map.get(line) ?? []), [from, to]])
    }
  }
  return map
}

function CodePane({ title, code, spans }: { title: string; code: string; spans: Span[] }) {
  const lines = code.split('\n').map((l) => l.replace(/\r$/, ''))
  const ranges = rangesByLine(spans, lines)

  return (
    <div className="card pane">
      <div className="pane-title">{title}</div>
      <pre>
        {lines.map((text, i) => (
          <div className="line" key={i}>
            <span className="no">{i + 1}</span>
            <span className="text">{highlight(text, ranges.get(i + 1) ?? [])}</span>
          </div>
        ))}
      </pre>
    </div>
  )
}

function highlight(text: string, ranges: [number, number][]) {
  if (ranges.length === 0) return text || ' '
  const covered = new Array<boolean>(text.length).fill(false)
  for (const [from, to] of ranges) for (let c = from; c < Math.min(to, text.length); c++) covered[c] = true

  const parts: { text: string; on: boolean }[] = []
  for (let c = 0; c < text.length; c++) {
    const last = parts[parts.length - 1]
    if (last && last.on === covered[c]) last.text += text[c]
    else parts.push({ text: text[c], on: covered[c] })
  }
  return parts.map((p, i) => (p.on ? <mark key={i}>{p.text}</mark> : <span key={i}>{p.text}</span>))
}

function SegmentList({ title, spans }: { title: string; spans: Span[] }) {
  return (
    <div className="card pane">
      <div className="pane-title">{title} ({spans.length})</div>
      <ol className="segments">
        {spans.map((s, i) => <li key={i}>{fmt(s)}</li>)}
        {spans.length === 0 && <li>Không có đoạn trùng.</li>}
      </ol>
    </div>
  )
}
