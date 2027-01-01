import { Link } from 'react-router'
import type { Column } from '../../components/ui/Table'
import { readAiReview, type Pair, type Submission } from '../../lib/report'
import { Risk, Score } from './parts'
import styles from './Report.module.css'
import { useReport } from './useReport'

function PairName({ pair, submission }: { pair: Pair; submission: Submission }) {
  const { label, paths } = useReport()
  return (
    <Link
      to={paths.compare(pair.a, pair.b)}
      className={styles.nameLink}
      aria-label={`${label(submission.name)}, so sánh ${label(pair.a.name)} với ${label(pair.b.name)}`}
    >
      {label(submission.name)}
    </Link>
  )
}

export function CompareLink({ a, b }: { a: Submission; b: Submission }) {
  const { label, paths } = useReport()
  return (
    <Link
      to={paths.compare(a, b)}
      className={styles.link}
      aria-label={`So sánh ${label(a.name)} với ${label(b.name)}`}
    >
      So sánh
    </Link>
  )
}

export function AiLevel({ pair }: { pair: Pair }) {
  const review = readAiReview(pair.source)
  if (review.state === 'done') return <span className={styles.labelStrong}>{review.level}</span>
  const text = { skipped: 'Không gửi AI', loading: 'Đang đánh giá', error: 'Chưa có' }[review.state]
  return <span className={styles.muted}>{text}</span>
}

/** Phần trăm do AI tự chấm, đặt cạnh "Độ giống" của thuật toán để so sánh. */
function AiScore({ pair }: { pair: Pair }) {
  const score = pair.source.ai_score
  if (score === null) return <span className={styles.muted}>–</span>
  return <span className={styles.labelStrong}>{score}%</span>
}

export const pairColumns: Column<Pair>[] = [
  { key: 'left', header: 'Bài bên trái', width: 132, cell: (pair) => <PairName pair={pair} submission={pair.a} /> },
  { key: 'right', header: 'Bài bên phải', cell: (pair) => <PairName pair={pair} submission={pair.b} /> },
  {
    key: 'score',
    header: 'Độ giống',
    width: 192,
    sorted: 'descending',
    cell: (pair) => <Score short value={pair.similarity} />,
  },
  { key: 'aiScore', header: 'AI chấm', width: 88, cell: (pair) => <AiScore pair={pair} /> },
  { key: 'longest', header: 'Đoạn dài nhất', width: 116, cell: (pair) => <span className={styles.soft}>{pair.longest} dòng</span> },
  { key: 'total', header: 'Tổng trùng khớp', width: 128, cell: (pair) => <span className={styles.soft}>{pair.total} dòng</span> },
  { key: 'risk', header: 'Mức nghi vấn', width: 116, cell: (pair) => <Risk value={pair.similarity} /> },
  { key: 'ai', header: 'AI đánh giá', width: 112, cell: (pair) => <AiLevel pair={pair} /> },
]
