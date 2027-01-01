import type { CodeRange, Scan, ScanPair } from './scans'
import type { RiskLevel } from '../components/ui/Badges'

export const DEFAULT_THRESHOLD = 50
export const HIGH = 70
export const CRITICAL = 85

export type LineSpan = { from: number; to: number }

export type Submission = {
  /** Số thứ tự theo tên, dùng trong đường dẫn và khi ẩn tên. Bắt đầu từ 1. */
  number: number
  name: string
  /** Độ giống cao nhất với một bài khác, từ 0 đến 100. */
  best: number
  /** Số dòng của đoạn trùng dài nhất. */
  longest: number
}

export type Pair = {
  a: Submission
  b: Submission
  similarity: number
  longest: number
  total: number
  source: ScanPair
}

export type Cluster = {
  number: number
  members: Submission[]
  pairs: Pair[]
  best: number
  average: number
}

export type Report = {
  /** Giống nhiều nhất trước. */
  submissions: Submission[]
  pairs: Pair[]
  /** Bài đã phân tích nhưng không giống bài nào, máy chủ không trả tên. */
  unmatched: number
  analyzed: number
  comparedPairs: number
  average: number
  median: number
}

export function levelOf(similarity: number, threshold: number): RiskLevel {
  if (similarity < threshold) return 'low'
  if (similarity >= CRITICAL) return 'critical'
  return similarity >= HIGH ? 'high' : 'review'
}

/** Gộp các khoảng chồng nhau. `gap` = 1 thì gộp cả hai khoảng nằm sát nhau. */
export function mergeSpans(spans: LineSpan[], gap = 0): LineSpan[] {
  const merged: LineSpan[] = []
  for (const span of [...spans].sort((x, y) => x.from - y.from)) {
    const last = merged.at(-1)
    if (last && span.from <= last.to + gap) last.to = Math.max(last.to, span.to)
    else merged.push({ ...span })
  }
  return merged
}

/** Tọa độ của backend có cuối không bao gồm, nên cột 0 nghĩa là dừng ở dòng trước. */
export function toLineSpans(ranges: CodeRange[]): LineSpan[] {
  return mergeSpans(
    ranges.map(({ start_line, end_line, end_column }) => ({
      from: start_line,
      to: end_column === 0 && end_line > start_line ? end_line - 1 : end_line,
    })),
    1,
  )
}

const lengths = (ranges: CodeRange[]) => toLineSpans(ranges).map(({ from, to }) => to - from + 1)
const sum = (values: number[]) => values.reduce((total, value) => total + value, 0)
const mean = (values: number[]) => (values.length ? sum(values) / values.length : 0)

function medianOf(values: number[]) {
  const sorted = [...values].sort((x, y) => x - y)
  const middle = Math.floor(sorted.length / 2)
  const high = sorted[middle] ?? 0
  return sorted.length % 2 ? high : (high + (sorted[middle - 1] ?? high)) / 2
}

export function buildReport(scan: Scan): Report {
  const names = [...new Set(scan.pairs.flatMap((pair) => [pair.submission_a, pair.submission_b]))]
  names.sort((x, y) => x.localeCompare(y, 'vi', { numeric: true }))
  const byName = new Map<string, Submission>(
    names.map((name, index) => [name, { number: index + 1, name, best: 0, longest: 0 }]),
  )

  const pairs = scan.pairs.flatMap((source): Pair[] => {
    const a = byName.get(source.submission_a)
    const b = byName.get(source.submission_b)
    if (!a || !b) return []
    const linesA = lengths(source.segments_a)
    const linesB = lengths(source.segments_b)
    const longest = Math.min(Math.max(0, ...linesA), Math.max(0, ...linesB))
    for (const submission of [a, b]) {
      submission.best = Math.max(submission.best, source.similarity)
      submission.longest = Math.max(submission.longest, longest)
    }
    const total = Math.min(sum(linesA), sum(linesB))
    const [left, right] = a.number < b.number ? [a, b] : [b, a]
    return [{ a: left, b: right, similarity: source.similarity, longest, total, source }]
  })
  pairs.sort((x, y) => y.similarity - x.similarity || x.a.number - y.a.number)

  const submissions = [...byName.values()].sort((x, y) => y.best - x.best || x.number - y.number)
  const analyzed = Math.max(scan.submission_count - scan.skipped.length, submissions.length)
  const unmatched = analyzed - submissions.length
  const scores = [...submissions.map((item) => item.best), ...Array<number>(unmatched).fill(0)]

  return {
    submissions,
    pairs,
    unmatched,
    analyzed,
    comparedPairs: (analyzed * (analyzed - 1)) / 2,
    average: mean(scores),
    median: medianOf(scores),
  }
}

/** Hai bài chung cluster khi nối được với nhau qua các cặp đạt ngưỡng. */
export function findClusters(pairs: Pair[], threshold: number): Cluster[] {
  const groupOf = new Map<Submission, Set<Submission>>()
  const linked = pairs.filter((pair) => pair.similarity >= threshold)
  for (const { a, b } of linked) {
    const merged = new Set([...(groupOf.get(a) ?? [a]), ...(groupOf.get(b) ?? [b])])
    merged.forEach((member) => groupOf.set(member, merged))
  }

  return [...new Set(groupOf.values())]
    .map((group) => {
      const inside = linked.filter((pair) => group.has(pair.a))
      return {
        members: [...group].sort((x, y) => y.best - x.best || x.number - y.number),
        pairs: inside,
        best: Math.max(...inside.map((pair) => pair.similarity)),
        average: mean(inside.map((pair) => pair.similarity)),
      }
    })
    .sort((x, y) => y.members.length - x.members.length || y.best - x.best)
    .map((cluster, index) => ({ ...cluster, number: index + 1 }))
}

/**
 * Rút gọn tên để dễ đọc: bỏ thư mục chung và đuôi tệp ("BT02/SV07.py" thành "SV07"),
 * bỏ tên tệp nếu bài nào cũng như nhau ("SV07/main.py" thành "SV07"). Trùng tên thì giữ nguyên.
 */
export function shortenNames(names: string[]): Map<string, string> {
  // Không có tên nào thì vòng lặp tìm thư mục chung bên dưới không bao giờ dừng.
  if (names.length === 0) return new Map()
  const paths = names.map((name) => name.split('/'))
  const first = paths[0] ?? []
  let shared = 0
  while (paths.every((path) => path.length > shared + 1 && path[shared] === first[shared])) shared++
  const sameFile =
    paths.length > 1 && paths.every((path) => path.length > shared + 1 && path.at(-1) === first.at(-1))
  const short = paths.map((path) => {
    const rest = path.slice(shared, sameFile ? -1 : undefined).join('/')
    return sameFile ? rest : rest.replace(/\.(py|cpp|cc|cxx|h|hpp)$/i, '')
  })
  const unique = new Set(short).size === names.length
  return new Map(names.map((name, index) => [name, (unique && short[index]) || name]))
}

const aiLevels = { high: 'Cao', medium: 'Cần xem', low: 'Thấp' }

export type AiReview =
  | { state: 'skipped' | 'loading' | 'error' }
  | { state: 'done'; level: string; text: string }

/** Backend trả nguyên văn câu trả lời của AI, thường là chuỗi JSON. */
export function readAiReview({ ai_status, ai_explanation, risk_level }: ScanPair): AiReview {
  if (ai_status === 'skipped') return { state: 'skipped' }
  if (ai_status === 'pending') return { state: 'loading' }
  if (ai_status === 'failed' || !risk_level) return { state: 'error' }

  let text = ai_explanation ?? ''
  try {
    const answer = JSON.parse(text.slice(text.indexOf('{'), text.lastIndexOf('}') + 1)) as {
      ai_explanation?: unknown
    }
    if (typeof answer.ai_explanation === 'string') text = answer.ai_explanation
  } catch {
    // Không phải JSON thì hiện nguyên văn.
  }
  return { state: 'done', level: aiLevels[risk_level], text }
}
