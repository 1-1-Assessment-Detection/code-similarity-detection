import { useCallback, useMemo } from 'react'
import { useParams } from 'react-router'
import { AiVerdict } from '../../components/blocks/AiVerdict'
import { CodePair, CodePane, CodePaneSkeleton } from '../../components/blocks/CodePane'
import { MessagePanel } from '../../components/blocks/MessagePanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { RiskBadge } from '../../components/ui/Badges'
import { Button, ButtonLink } from '../../components/ui/Button'
import { formatPercent } from '../../lib/format'
import {
  buildReport,
  DEFAULT_THRESHOLD,
  HIGH,
  levelOf,
  readAiReview,
  shortenNames,
  toLineSpans,
  type Pair,
} from '../../lib/report'
import { scansApi, type CompareFile, type Scan } from '../../lib/scans'
import { useRequest } from '../../lib/useRequest'
import { AppShell } from '../AppShell'
import styles from './SubmissionReport.module.css'

/** Báo cáo của một bài, mở từ liên kết report_url mà Nhóm 1.2 nhận được. */
export function SubmissionReportPage() {
  const { scanId = '', submissionId = '' } = useParams()
  const load = useCallback(() => scansApi.get(scanId), [scanId])
  const { data: scan, error, retry } = useRequest(load, ({ ai_pending }) =>
    ai_pending > 0 ? 5000 : undefined,
  )

  if (scan) return <Content scan={scan} submissionId={submissionId} />
  const notFound = error?.code === 'not_found'
  return (
    <AppShell active="scans" compact>
      <PageHeader size="sm" title={`Báo cáo bài nộp ${submissionId}`} />
      {error ? (
        <MessagePanel
          tone="error"
          title={notFound ? 'Không tìm thấy lượt quét' : 'Chưa tải được báo cáo'}
          action={!notFound && <Button onClick={retry}>Thử lại</Button>}
        >
          {notFound ? 'Liên kết không đúng hoặc lượt quét không còn nữa.' : error.message}
        </MessagePanel>
      ) : (
        <Loading titles={[submissionId, 'Bài đối chiếu']} />
      )}
    </AppShell>
  )
}

function Loading({ titles }: { titles: [string, string] }) {
  return (
    <div role="status">
      <span className="visually-hidden">Đang tải báo cáo</span>
      <CodePair>
        <CodePaneSkeleton title={titles[0]} />
        <CodePaneSkeleton title={titles[1]} />
      </CodePair>
    </div>
  )
}

function Content({ scan, submissionId }: { scan: Scan; submissionId: string }) {
  const report = useMemo(() => buildReport(scan), [scan])
  const label = useMemo(() => {
    const names = shortenNames(report.submissions.map((item) => item.name))
    return (name: string) => names.get(name) ?? name
  }, [report])
  const pair = report.pairs.find(({ a, b }) => a.name === submissionId || b.name === submissionId)
  const skipped = scan.skipped.find((item) => item.submission === submissionId)
  const name = label(submissionId)

  return (
    <AppShell active="scans" compact>
      <PageHeader
        size="sm"
        title={`Báo cáo bài nộp của ${name}`}
        details={[
          { label: 'Mã bài', value: submissionId, mono: true },
          { label: 'Mã lượt quét', value: scan.scan_id, mono: true },
          { label: 'Trạng thái', value: scan.status === 'failed' ? 'Thất bại' : 'Hoàn tất' },
        ]}
        action={
          <ButtonLink to={`/results/${scan.scan_id}`} variant="secondary" icon="arrow-right">
            Mở kết quả đầy đủ
          </ButtonLink>
        }
      />
      {pair ? (
        <Closest scan={scan} pair={pair} submissionId={submissionId} label={label}>
          {`Trong lượt quét này có ${scan.submission_count} bài nộp, ${
            report.submissions.filter((item) => item.best >= HIGH).length
          } bài ở mức nguy cơ cao, mức giống nhau cao nhất là ${formatPercent(report.pairs[0]?.similarity ?? 0)}.`}
        </Closest>
      ) : (
        <MessagePanel title={skipped ? 'Bài này không được so sánh' : 'Không có kết quả cho bài này'}>
          {skipped
            ? skipped.reason
            : 'Bài không giống bài nào khác trong lượt quét, hoặc mã bài trong liên kết không đúng.'}
        </MessagePanel>
      )}
      <p className={styles.disclaimer}>
        Kết quả chỉ giúp tìm bài cần đọc lại. Người chấm quyết định bài có sao chép hay không.
      </p>
    </AppShell>
  )
}

type ClosestProps = {
  scan: Scan
  pair: Pair
  submissionId: string
  label: (name: string) => string
  children: string
}

/** So bài đang xem với bài giống nó nhất. */
function Closest({ scan, pair, submissionId, label, children }: ClosestProps) {
  const other = pair.a.name === submissionId ? pair.b.name : pair.a.name
  const load = useCallback(
    () => scansApi.compare(scan.scan_id, submissionId, other),
    [scan.scan_id, submissionId, other],
  )
  const { data, error, retry } = useRequest(load)
  const review = readAiReview(pair.source)
  const otherLabel = label(other) === other ? other : `${label(other)} (${other})`

  const pane = (file: CompareFile, role: string) => {
    const spans = toLineSpans(file.segments)
    const lines = spans.map(({ from, to }) => (from === to ? from : `${from}–${to}`)).join(', ')
    return (
      <CodePane
        title={`${label(file.name)}, ${role}`}
        subtitle={`Dòng trùng: ${lines || 'không có'}`}
        code={file.code}
        spans={spans}
        mark="algo"
      />
    )
  }

  return (
    <>
      <div className={styles.summary}>
        <div className={styles.score}>
          <div>
            <p>{formatPercent(pair.similarity)}</p>
            <RiskBadge level={levelOf(pair.similarity, DEFAULT_THRESHOLD)} />
          </div>
          <p>
            Giống nhất với bài của {otherLabel}. {children}
          </p>
        </div>
        {review.state === 'done' ? (
          <AiVerdict state="done" level={review.level}>
            {review.text}
          </AiVerdict>
        ) : (
          review.state !== 'skipped' && <AiVerdict state={review.state} />
        )}
      </div>
      {error ? (
        <MessagePanel
          tone="error"
          title="Chưa tải được hai bài để so sánh"
          action={<Button onClick={retry}>Thử lại</Button>}
        >
          {error.message}
        </MessagePanel>
      ) : data ? (
        <CodePair>
          {pane(data.a, 'bài nộp này')}
          {pane(data.b, 'bài đối chiếu')}
        </CodePair>
      ) : (
        <Loading titles={[`${label(submissionId)}, bài nộp này`, `${label(other)}, bài đối chiếu`]} />
      )}
    </>
  )
}
