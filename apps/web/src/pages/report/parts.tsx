import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { ClusterGraph } from '../../components/blocks/ClusterGraph'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Pagination, type PaginationProps } from '../../components/blocks/Pagination'
import { RiskBadge, SimilarityScore, SubmissionChip } from '../../components/ui/Badges'
import { Banner } from '../../components/ui/Banner'
import { Breadcrumb } from '../../components/ui/Links'
import { cx } from '../../lib/cx'
import { formatTime } from '../../lib/format'
import { levelOf, type Cluster, type Submission } from '../../lib/report'
import styles from './Report.module.css'
import { useReport } from './useReport'

export const languageNames = { python: 'Python', cpp: 'C++' }

/** Tên lượt quét, trạng thái và vài thông tin ngắn ở đầu các trang danh sách. */
export function ReportHeader() {
  const { scan } = useReport()
  return (
    <PageHeader
      size="sm"
      title={scan.name}
      state="done"
      details={[
        { label: 'Mã lượt quét', value: scan.scan_id, mono: true },
        { label: 'Ngôn ngữ', value: languageNames[scan.language] },
        { label: 'Tạo lúc', value: formatTime(scan.created_at) },
      ]}
    />
  )
}

type SectionProps = { title: string; description?: ReactNode; aside?: ReactNode }

export function SectionTitle({ title, description, aside }: SectionProps) {
  return (
    <div className={styles.sectionTitle}>
      <div>
        <h2>{title}</h2>
        {description && <p>{description}</p>}
      </div>
      {aside}
    </div>
  )
}

type CardProps = SectionProps & {
  children?: ReactNode
  /** Các phần nằm sát nhau, dùng cho thẻ chứa bảng tóm tắt. */
  tight?: boolean
}

export function Card({ title, description, children, tight }: CardProps) {
  return (
    <section className={cx(styles.card, tight && styles.tight)}>
      <h2>{title}</h2>
      {description && <p className={styles.cardDescription}>{description}</p>}
      {children}
    </section>
  )
}

/** Đường dẫn, tiêu đề và mức nghi vấn của trang chi tiết. */
export function DetailHeader({ parent, title, current, best, description }: {
  parent: { to: string; label: string }
  title: string
  current: string
  best: number
  description: string
}) {
  const { threshold } = useReport()
  return (
    <>
      <Breadcrumb to={parent.to} parent={parent.label} current={current} />
      <header className={styles.detailHeader}>
        <div>
          <h1>{title}</h1>
          <RiskBadge level={levelOf(best, threshold)} />
        </div>
        <p>{description}</p>
      </header>
    </>
  )
}

export function SubmissionLink({ submission }: { submission: Submission }) {
  const { label, paths } = useReport()
  return (
    <Link to={paths.submission(submission)} className={styles.nameLink}>
      {label(submission.name)}
    </Link>
  )
}

export function ClusterLink({ cluster }: { cluster: Cluster }) {
  const { label, paths } = useReport()
  const shown = cluster.members.slice(0, 8)
  const rest = cluster.members.length - shown.length
  return (
    <Link to={paths.cluster(cluster)} className={styles.members} aria-label={`Mở cluster ${cluster.number}`}>
      {shown.map((member) => (
        <SubmissionChip key={member.number} code={label(member.name)} />
      ))}
      {rest > 0 && <span className={styles.soft}>và {rest} bài khác</span>}
    </Link>
  )
}

export function Score({ value, short, pill }: { value: number; short?: boolean; pill?: boolean }) {
  const { threshold } = useReport()
  return (
    <SimilarityScore
      value={value / 100}
      level={levelOf(value, threshold)}
      variant={pill ? 'pill' : short ? 'bar-short' : 'bar'}
    />
  )
}

export function Risk({ value }: { value: number }) {
  const { threshold } = useReport()
  return <RiskBadge level={levelOf(value, threshold)} />
}

export function TablePagination(props: PaginationProps) {
  return (
    <div className={styles.paging}>
      <Pagination {...props} />
    </div>
  )
}

export function SkippedNote() {
  const { scan, label } = useReport()
  if (scan.skipped.length === 0) return null
  const text = scan.skipped.map((item) => `${label(item.submission)} (${item.reason})`).join('; ')
  return (
    <p className={styles.note}>
      Bỏ qua {scan.skipped.length} bài: {text}
    </p>
  )
}

export function TimelineCard() {
  return (
    <Card title="Dòng thời gian" description="Bài nào được nộp trước.">
      <Banner tone="info">Lượt quét này không có thời điểm nộp bài, nên chưa vẽ được dòng thời gian.</Banner>
    </Card>
  )
}

export function ClusterGraphCard({ cluster, current }: { cluster: Cluster; current?: Submission }) {
  const { label, threshold } = useReport()
  return (
    <Card title="Sơ đồ nhóm" description="Các bài trong cùng nhóm và độ giống giữa từng cặp.">
      <ClusterGraph
        compact
        clusters={[cluster]}
        threshold={threshold}
        label={label}
        selected={current && new Set([current.number])}
      />
    </Card>
  )
}
