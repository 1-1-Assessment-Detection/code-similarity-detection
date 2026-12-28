import { useCallback } from 'react'
import { Link, useParams } from 'react-router'
import { Histogram, type Bin } from '../../components/blocks/Histogram'
import { Button } from '../../components/ui/Button'
import { CodeLine } from '../../components/ui/Code'
import { EmptyState } from '../../components/ui/EmptyState'
import { InfoItem } from '../../components/ui/Info'
import { Table } from '../../components/ui/Table'
import type { Pair, Submission } from '../../lib/report'
import { scansApi } from '../../lib/scans'
import { useRequest } from '../../lib/useRequest'
import { NotInReport } from './NotInReport'
import { binTitle, countByScore } from './scoreBins'
import { CompareLink } from './pairColumns'
import {
  Card,
  ClusterGraphCard,
  DetailHeader,
  languageNames,
  Score,
  SectionTitle,
  SubmissionLink,
  TablePagination,
  TimelineCard,
} from './parts'
import styles from './Report.module.css'
import { usePagination } from './usePagination'
import { useReport } from './useReport'

export function SubmissionPage() {
  const { submissionNumber } = useParams()
  const { report, paths } = useReport()
  const submission = report.submissions.find((item) => String(item.number) === submissionNumber)
  const pairs = report.pairs.filter(({ a, b }) => a === submission || b === submission)

  if (!submission || !pairs[0]) {
    return <NotInReport title="Không có bài nộp này" to={paths.page('submissions')} action="Xem các bài nộp" />
  }
  return <SubmissionView key={submission.number} submission={submission} pairs={pairs} closest={pairs[0]} />
}

type ViewProps = { submission: Submission; pairs: Pair[]; closest: Pair }

function SubmissionView({ submission, pairs, closest }: ViewProps) {
  const { scan, clusterOf, label, paths } = useReport()
  const { visible, pagination } = usePagination(pairs, 20)
  const name = label(submission.name)
  const cluster = clusterOf(submission)
  const other = ({ a, b }: Pair) => (a === submission ? b : a)

  // Backend chỉ trả mã nguồn khi so một cặp, nên lấy qua cặp giống nhất.
  const peer = other(closest).name
  const load = useCallback(
    () => scansApi.compare(scan.scan_id, submission.name, peer),
    [scan.scan_id, submission.name, peer],
  )
  const { data, error, retry } = useRequest(load)
  const lines = data?.a.code.replace(/\r?\n$/, '').split(/\r?\n/)

  return (
    <div className={styles.detailPage}>
      <DetailHeader
        parent={{ to: paths.page('submissions'), label: 'So theo bài nộp' }}
        title={`Bài nộp ${name}`}
        current={name}
        best={submission.best}
        description="Độ giống của bài này với các bài còn lại và mã nguồn của bài."
      />
      <div className={styles.detail}>
        <div className={styles.column}>
          <section className={styles.tableCard}>
            <div className={styles.tableTitle}>
              <SectionTitle title="So sánh với bài khác" description={`Xếp theo độ giống với ${name}.`} />
            </div>
            <Table
              caption={`Các bài giống ${name}`}
              rowSize="xs"
              minWidth={640}
              rows={visible}
              rowKey={(pair) => other(pair).name}
              columns={[
                { key: 'name', header: 'Bài nộp', cell: (pair) => <SubmissionLink submission={other(pair)} /> },
                {
                  key: 'score',
                  header: 'Độ giống',
                  width: 256,
                  sorted: 'descending',
                  cell: (pair) => <Score value={pair.similarity} />,
                },
                {
                  key: 'cluster',
                  header: 'Cluster',
                  width: 146,
                  cell: (pair) => {
                    const found = clusterOf(other(pair))
                    return (
                      <span className={found && found === cluster ? styles.strong : styles.soft}>
                        {found ? `Cluster ${found.number}` : 'Không'}
                      </span>
                    )
                  },
                },
                {
                  key: 'action',
                  header: '',
                  label: 'Thao tác',
                  width: 96,
                  cell: (pair) => <CompareLink a={submission} b={other(pair)} />,
                },
              ]}
            />
            <TablePagination {...pagination} />
          </section>
          <TimelineCard />
          <Card title="Mã nguồn" description={`Mã của bài ${name}, đã bỏ phần khung của đề và chú thích.`}>
            {error ? (
              <EmptyState
                icon="circle-alert"
                tone="error"
                title="Chưa tải được mã nguồn"
                description={error.message}
                action={
                  <Button variant="secondary" onClick={retry}>
                    Thử lại
                  </Button>
                }
              />
            ) : (
              // Vùng cuộn phải nhận được focus thì mới cuộn được bằng bàn phím.
              // eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex
              <div className={styles.code} tabIndex={0} role="region" aria-label={`Mã của ${name}`}>
                <div>
                  {lines?.map((line, index) => (
                    <CodeLine key={index} number={index + 1}>
                      {line}
                    </CodeLine>
                  )) ?? <p className={styles.codeLoading}>Đang tải mã nguồn…</p>}
                </div>
              </div>
            )}
          </Card>
        </div>
        <div className={styles.column}>
          <Card title="Thông tin">
            <InfoItem icon="file-code">{name}</InfoItem>
            <InfoItem icon="list-ordered">
              {lines ? `${lines.length} dòng, ` : ''}
              {languageNames[scan.language]}
            </InfoItem>
            <InfoItem icon="users">
              {cluster ? (
                <Link to={paths.cluster(cluster)} className={styles.link}>
                  Cluster {cluster.number}
                </Link>
              ) : (
                'Không thuộc cluster nào'
              )}
            </InfoItem>
          </Card>
          {cluster && <ClusterGraphCard cluster={cluster} current={submission} />}
          <ScoreChart submission={submission} />
          <LongestChart submission={submission} />
        </div>
      </div>
    </div>
  )
}

/** Tô đỏ cột chứa bài đang xem. */
function highlight(name: string, active: boolean): Pick<Bin, 'tone' | 'tag'> {
  return active ? { tone: 'critical', tag: name } : { tone: 'primary' }
}

function ScoreChart({ submission }: { submission: Submission }) {
  const { report, label } = useReport()
  const name = label(submission.name)
  const own = Math.min(9, Math.floor(submission.best / 10))
  return (
    <Card title="Phân phối độ giống" description={`Độ giống cao nhất của mỗi bài. Cột đỏ là khoảng có ${name}.`}>
      <Histogram
        label="Phân phối độ giống cao nhất của mỗi bài"
        maxTicks={2}
        bins={countByScore(report.submissions, report.unmatched).map((count, index) => ({
          title: binTitle(index),
          label: String(index * 10),
          count,
          ...highlight(name, index === own),
        }))}
        footer={<p className={styles.chartNote}>Độ giống cao nhất, theo khoảng 10% (bắt đầu từ số ghi)</p>}
      />
    </Card>
  )
}

const LONGEST_BINS = 7

function LongestChart({ submission }: { submission: Submission }) {
  const { report, label } = useReport()
  const name = label(submission.name)
  const longest = Math.max(...report.submissions.map((item) => item.longest))
  const size = Math.ceil((longest + 1) / LONGEST_BINS)
  const counts = Array<number>(Math.ceil((longest + 1) / size)).fill(0)
  counts[0] = report.unmatched
  for (const item of report.submissions) {
    const index = Math.floor(item.longest / size)
    counts[index] = (counts[index] ?? 0) + 1
  }
  const own = Math.floor(submission.longest / size)
  const rangeOf = (index: number) =>
    size === 1 ? String(index) : `${index * size}–${(index + 1) * size - 1}`

  return (
    <Card title="Đoạn trùng dài nhất" description={`Đoạn dài nhất của mỗi bài. Cột đỏ là khoảng có ${name}.`}>
      <Histogram
        label="Phân phối đoạn trùng dài nhất của mỗi bài"
        maxTicks={2}
        bins={counts.map((count, index) => ({
          title: `${rangeOf(index)} dòng`,
          label: rangeOf(index),
          count,
          ...highlight(name, index === own),
        }))}
        footer={<p className={styles.chartNote}>Số dòng của đoạn dài nhất</p>}
      />
    </Card>
  )
}
