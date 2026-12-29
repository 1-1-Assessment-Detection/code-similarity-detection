import { Link } from 'react-router'
import { Histogram, type Bin } from '../../components/blocks/Histogram'
import { MessagePanel } from '../../components/blocks/MessagePanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import type { RiskLevel } from '../../components/ui/Badges'
import { ButtonLink } from '../../components/ui/Button'
import { Icon } from '../../components/ui/Icon'
import { InfoItem, StatCard } from '../../components/ui/Info'
import { Slider } from '../../components/ui/Slider'
import { Table } from '../../components/ui/Table'
import { formatCount, formatPercent, formatTime } from '../../lib/format'
import { CRITICAL, HIGH, levelOf } from '../../lib/report'
import styles from './Overview.module.css'
import { Card, ClusterLink, languageNames, Risk, Score, SubmissionLink } from './parts'
import reportStyles from './Report.module.css'
import { binTitle, countByScore } from './scoreBins'
import { useReport } from './useReport'

const TOP_SUBMISSIONS = 10
const TOP_CLUSTERS = 6
const TOP_SKIPPED = 3
const tones = { low: 'muted', review: 'review', high: 'high', critical: 'critical' } as const

export function OverviewPage() {
  const { scan, report, clusters, threshold, setThreshold, label, paths } = useReport()
  const { submissions, average, median, analyzed, comparedPairs } = report
  const top = report.pairs[0]
  const suspects = submissions.filter((item) => item.best >= threshold)
  const valueClass = (value: number) => styles[levelOf(value, threshold) satisfies RiskLevel]

  const bins = countByScore(submissions, report.unmatched).map((count, index): Bin => ({
    title: binTitle(index),
    count,
    tone: tones[levelOf(index * 10, threshold)],
    tag: String(count),
  }))

  return (
    <>
      <PageHeader size="sm" title={scan.name} state="done" description="Báo cáo kiểm tra trùng lặp mã nguồn" />

      <div className={styles.top}>
        <section className={styles.info}>
          <h2>Thông tin báo cáo</h2>
          <InfoItem icon="clock">{formatTime(scan.created_at)}</InfoItem>
          <InfoItem icon="file-archive">{scan.submission_count} bài nộp</InfoItem>
          <InfoItem icon="file-code">{languageNames[scan.language]}</InfoItem>
          <InfoItem icon="list-ordered">{formatCount(comparedPairs)} cặp đã so</InfoItem>
          <InfoItem icon="tag">
            <code className={styles.scanId}>{scan.scan_id}</code>
          </InfoItem>
          {(scan.skipped.length > 0 || scan.warnings.length > 0) && (
            <div className={styles.skipped}>
              <Icon name="triangle-alert" />
              <div>
                {scan.skipped.length > 0 && <h3>Bỏ qua {scan.skipped.length} bài</h3>}
                {scan.skipped.slice(0, TOP_SKIPPED).map((item) => (
                  <p key={item.submission}>
                    {label(item.submission)}: {item.reason}
                  </p>
                ))}
                {scan.skipped.length > TOP_SKIPPED && (
                  <Link to={paths.page('submissions')} className={reportStyles.link}>
                    Xem tất cả
                  </Link>
                )}
                {scan.warnings.map((warning) => (
                  <p key={warning}>{warning}</p>
                ))}
              </div>
            </div>
          )}
        </section>

        <div className={styles.stats}>
          <StatCard
            icon="chart-spline"
            label="Chỉ số tương đồng cao nhất"
            value={
              <span className={valueClass(top?.similarity ?? 0)}>{formatPercent(top?.similarity ?? 0)}</span>
            }
            hint={top ? `${label(top.a.name)} và ${label(top.b.name)}` : 'Không có cặp nào giống nhau'}
            link={
              suspects.length > 0 ? { to: paths.page('submissions'), label: 'Xem bài nộp' } : undefined
            }
          />
          <StatCard
            icon="equal-approximately"
            label="Chỉ số tương đồng trung bình"
            value={<span className={valueClass(average)}>{formatPercent(average)}</span>}
            hint={`Trung vị ${formatPercent(median)}`}
          />
          <StatCard
            icon="users"
            label="Chỉ số cluster"
            value={clusters.length}
            hint={`Theo ngưỡng hiện tại ${threshold}%`}
            link={clusters.length > 0 ? { to: paths.page('clusters'), label: 'Xem cluster' } : undefined}
          />
        </div>

        <section className={styles.distribution}>
          <header>
            <h2>Phân phối độ tương đồng</h2>
            <div className={styles.threshold}>
              <span aria-hidden>Ngưỡng ≥ {threshold}%</span>
              <Slider label="Ngưỡng" value={threshold} onValueChange={setThreshold} />
            </div>
          </header>
          <Histogram
            tall
            label="Phân phối độ tương đồng, theo độ giống cao nhất của mỗi bài"
            bins={bins}
            edges={Array.from({ length: 11 }, (_, index) => `${index * 10}%`)}
            marker={{ at: threshold, label: 'Ngưỡng' }}
            bands={[
              { label: 'Dưới ngưỡng', from: 0, to: threshold, tone: 'muted' },
              { label: 'Cần xem', from: threshold, to: HIGH, tone: 'review' },
              { label: 'Cao', from: Math.max(threshold, HIGH), to: CRITICAL, tone: 'high' },
              { label: 'Rất cao', from: Math.max(threshold, CRITICAL), to: 100, tone: 'critical' },
            ]}
            footer="Độ giống cao nhất của mỗi bài"
          />
        </section>
      </div>

      {suspects.length === 0 ? (
        <MessagePanel
          title="Chưa thấy cặp bài nào đáng nghi"
          action={
            <ButtonLink to="/" variant="secondary" icon="upload">
              Quét tệp khác
            </ButtonLink>
          }
        >
          {analyzed > 1
            ? `Cả ${formatCount(comparedPairs)} cặp đều giống nhau dưới ${threshold}%, mức mà hệ thống bắt đầu đưa vào danh sách cần xem.`
            : 'Cần ít nhất hai bài nộp để so sánh.'}
          <br />
          Nếu bạn chờ đợi kết quả khác, hãy kiểm tra ZIP đã có đủ bài và file mã khung đúng với đề.
        </MessagePanel>
      ) : (
        <div className={styles.bottom}>
          <Card title="Bài nộp" description="Các bài đáng nghi nhất, hữu ích khi chấm bài thi." tight>
            <Table
              caption="Các bài đáng nghi nhất"
              variant="summary"
              rowSize="sm"
              rows={suspects.slice(0, TOP_SUBMISSIONS)}
              rowKey={(row) => row.name}
              columns={[
                { key: 'name', header: 'Bài nộp', cell: (row) => <SubmissionLink submission={row} /> },
                {
                  key: 'score',
                  header: 'Độ giống cao nhất',
                  width: 140,
                  align: 'end',
                  cell: (row) => <Score pill value={row.best} />,
                },
              ]}
            />
            <Link to={paths.page('submissions')} className={styles.all}>
              Xem tất cả {suspects.length} bài đáng nghi
            </Link>
          </Card>
          <Card title="Cluster" description="Gom các bài giống nhau thành nhóm, hữu ích khi chấm bài tập." tight>
            <Table
              caption="Các nhóm bài giống nhau"
              variant="summary"
              rowSize="lg"
              rows={clusters.slice(0, TOP_CLUSTERS)}
              rowKey={(row) => String(row.number)}
              columns={[
                { key: 'members', header: 'Bài nộp trong nhóm', cell: (row) => <ClusterLink cluster={row} /> },
                {
                  key: 'risk',
                  header: '',
                  label: 'Mức nghi vấn',
                  width: 120,
                  align: 'end',
                  cell: (row) => <Risk value={row.best} />,
                },
              ]}
            />
            <Link to={paths.page('clusters')} className={styles.all}>
              Xem tất cả {clusters.length} cluster
            </Link>
          </Card>
        </div>
      )}
    </>
  )
}
