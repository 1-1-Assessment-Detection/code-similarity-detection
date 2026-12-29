import { useCallback, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { AiVerdict } from '../../components/blocks/AiVerdict'
import { CodePair, CodePane, CodePaneSkeleton, DiffPane } from '../../components/blocks/CodePane'
import { MessagePanel } from '../../components/blocks/MessagePanel'
import { Button } from '../../components/ui/Button'
import { Icon } from '../../components/ui/Icon'
import { IconButton } from '../../components/ui/IconButton'
import { Breadcrumb } from '../../components/ui/Links'
import { Tab, TabList, TabPanel, Tabs } from '../../components/ui/Tabs'
import { diffLines } from '../../lib/diff'
import { formatPercent } from '../../lib/format'
import { mergeSpans, readAiReview, toLineSpans, type Pair, type Submission } from '../../lib/report'
import { scansApi, type CompareFile, type Comparison } from '../../lib/scans'
import { useRequest } from '../../lib/useRequest'
import { cx } from '../../lib/cx'
import styles from './Compare.module.css'
import { NotInReport } from './NotInReport'
import { Risk } from './parts'
import reportStyles from './Report.module.css'
import { useReport } from './useReport'

/** Từ mức này hai bài gần như giống hệt, xem chỗ khác nhau nhanh hơn. */
const OPEN_DIFF_FROM = 80

/** Tạm ẩn cách xem "Đoạn trùng", chỉ còn "Khác biệt". Đổi thành true để hiện lại. */
const SHOW_MATCHES: boolean = false

export function ComparePage() {
  const { left: leftNumber, right: rightNumber } = useParams()
  const { report, paths } = useReport()
  const find = (number?: string) => report.submissions.find((item) => String(item.number) === number)
  const left = find(leftNumber)
  const right = find(rightNumber)
  const pair = report.pairs.find(
    ({ a, b }) => (a === left && b === right) || (a === right && b === left),
  )

  if (!left || !right || !pair) {
    return <NotInReport title="Không có cặp bài này" to={paths.page('pairs')} action="Xem các cặp bài" />
  }
  // Mở cặp khác thì chọn lại cách xem, còn đổi chỗ hai bài thì giữ nguyên.
  const key = `${pair.a.number}-${pair.b.number}`
  return <CompareView key={key} pair={pair} left={left} right={right} />
}

type Sides = { pair: Pair; left: Submission; right: Submission }

function CompareView({ pair, left, right }: Sides) {
  const { scan, label, paths, maskText } = useReport()
  const navigate = useNavigate()
  const autoDiff = pair.similarity >= OPEN_DIFF_FROM
  const [view, setView] = useState(autoDiff || !SHOW_MATCHES ? 'diff' : 'matches')
  const [showNotice, setShowNotice] = useState(autoDiff && SHOW_MATCHES)
  const [mark, setMark] = useState<'algo' | 'ai'>('algo')

  // AI chấm xong thì tải lại, vì lúc đó mới có các dòng AI chỉ ra.
  const aiStatus = pair.source.ai_status
  const load = useCallback(
    () => {
      void aiStatus
      return scansApi.compare(scan.scan_id, left.name, right.name)
    },
    [scan.scan_id, left.name, right.name, aiStatus],
  )
  const { data, error, retry } = useRequest(load)

  const title = `${label(left.name)} và ${label(right.name)}`
  const review = readAiReview(pair.source)
  const hasAiLines = Boolean(data?.a.ai_lines && data.b.ai_lines)
  const shownMark = hasAiLines ? mark : 'algo'
  const verdict =
    review.state === 'done' ? (
      <AiVerdict state="done" level={review.level}>
        {maskText(review.text)}
      </AiVerdict>
    ) : (
      review.state !== 'skipped' && <AiVerdict state={review.state} />
    )

  if (error) {
    return (
      <>
        <Breadcrumb to={paths.page('pairs')} parent="So theo cặp" current={title} />
        <h1 className={styles.title}>{title}</h1>
        <MessagePanel
          tone="error"
          title="Chưa tải được hai bài để so sánh"
          action={<Button onClick={retry}>Thử lại</Button>}
        >
          {error.message}
        </MessagePanel>
      </>
    )
  }

  return (
    <>
      <Breadcrumb to={paths.page('pairs')} parent="So theo cặp" current={title} />
      <Tabs value={shownMark} onValueChange={(next) => setMark(next === 'ai' ? 'ai' : 'algo')}>
        <header className={styles.header}>
          <div className={styles.heading}>
            <h1 className={styles.title}>{title}</h1>
            <p className={styles.score}>{formatPercent(pair.similarity)}</p>
            <p className={styles.scoreUnit}>giống nhau</p>
            <Risk value={pair.similarity} />
          </div>
          {view === 'matches' && hasAiLines && (
            <div className={styles.marks}>
              <span>Tô đoạn trùng</span>
              <TabList aria-label="Tô đoạn trùng" className={reportStyles.tabs}>
                <Tab value="algo">Theo thuật toán</Tab>
                <Tab value="ai">Theo AI</Tab>
              </TabList>
            </div>
          )}
        </header>
      </Tabs>

      <Tabs value={view} onValueChange={setView} className={styles.view}>
        <div className={styles.toolbar}>
          {SHOW_MATCHES && (
            <TabList aria-label="Cách so sánh" className={reportStyles.tabs}>
              <Tab value="matches">Đoạn trùng</Tab>
              <Tab value="diff">Khác biệt</Tab>
            </TabList>
          )}
          <IconButton
            outlined
            icon="arrow-left-right"
            label="Đổi chỗ hai bài"
            tone="primary"
            className={styles.swap}
            onClick={() => void navigate(paths.compare(right, left), { replace: true })}
          />
          <dl className={styles.facts}>
            <div>
              <Icon name="file-code" />
              <dt>Đoạn dài nhất</dt>
              <dd>{pair.longest} dòng</dd>
            </div>
            <div>
              <Icon name="file-code" />
              <dt>Tổng trùng khớp</dt>
              <dd>{pair.total} dòng</dd>
            </div>
          </dl>
        </div>

        <TabPanel value="matches" className={styles.panel}>
          {verdict}
          {data ? (
            <Matches data={data} left={left} right={right} mark={shownMark} />
          ) : (
            <Loading left={left} right={right} />
          )}
        </TabPanel>

        <TabPanel value="diff" className={styles.panel}>
          {!SHOW_MATCHES && verdict}
          {showNotice && (
            <div className={styles.notice}>
              <Icon name="info" />
              <p>Đang mở sẵn phần khác biệt vì hai bài giống nhau từ {OPEN_DIFF_FROM}% trở lên.</p>
              <IconButton icon="x" size="sm" label="Đóng ghi chú" onClick={() => setShowNotice(false)} />
            </div>
          )}
          {data ? (
            <Differences data={data} left={left} right={right} />
          ) : (
            <Loading left={left} right={right} />
          )}
        </TabPanel>
      </Tabs>
    </>
  )
}

type ContentProps = { data: Comparison; left: Submission; right: Submission }

function Loading({ left, right }: { left: Submission; right: Submission }) {
  const { label } = useReport()
  return (
    <div role="status">
      <span className="visually-hidden">Đang tải mã của hai bài</span>
      <CodePair>
        <CodePaneSkeleton title={label(left.name)} />
        <CodePaneSkeleton title={label(right.name)} />
      </CodePair>
    </div>
  )
}

/** Tiêu đề của hai khung mã, giống nhau ở cả hai cách xem. */
function useFrames({ data, left, right }: ContentProps) {
  const { label, paths } = useReport()
  const frame = (submission: Submission, other: Submission, inOther: number) => ({
    title: label(submission.name),
    subtitle: `${formatPercent(inOther)} nằm trong ${label(other.name)}`,
    actions: (
      <Link
        to={paths.submission(submission)}
        className={styles.paneLink}
        aria-label={`Xem bài nộp ${label(submission.name)}`}
      >
        Xem bài nộp
      </Link>
    ),
  })
  return [frame(left, right, data.a_in_b), frame(right, left, data.b_in_a)] as const
}

export function spansOf(file: CompareFile, mark: 'algo' | 'ai') {
  if (mark === 'algo') return toLineSpans(file.segments)
  return mergeSpans((file.ai_lines ?? []).map(({ from_line, to_line }) => ({ from: from_line, to: to_line })))
}

const CODE_NOTE = 'Mã đã bỏ phần khung của đề và chú thích, số dòng giữ như bài gốc.'

function Matches({ mark, ...props }: ContentProps & { mark: 'algo' | 'ai' }) {
  const [leftFrame, rightFrame] = useFrames(props)
  const { data } = props
  return (
    <>
      <CodePair>
        <CodePane key={`a-${mark}`} {...leftFrame} code={data.a.code} spans={spansOf(data.a, mark)} mark={mark} />
        <CodePane key={`b-${mark}`} {...rightFrame} code={data.b.code} spans={spansOf(data.b, mark)} mark={mark} />
      </CodePair>
      <p className={styles.legend}>
        <span className={cx(styles.swatch, mark === 'ai' && styles.aiSwatch)} />
        <strong>{mark === 'ai' ? 'Dòng AI cho là cùng cách làm.' : 'Đoạn trùng theo thuật toán.'}</strong>
        <span>{CODE_NOTE}</span>
      </p>
    </>
  )
}

function Differences(props: ContentProps) {
  const { label } = useReport()
  const [leftFrame, rightFrame] = useFrames(props)
  const { data, left, right } = props
  const rows = useMemo(
    () => diffLines(data.a.code.split(/\r?\n/), data.b.code.split(/\r?\n/)),
    [data],
  )
  return (
    <>
      <CodePair>
        <DiffPane {...leftFrame} rows={rows} side="left" />
        <DiffPane {...rightFrame} rows={rows} side="right" />
      </CodePair>
      <ul className={styles.diffLegend}>
        <li>
          <span className={styles.removed}>−</span>
          Dòng khác ở {label(left.name)}
        </li>
        <li>
          <span className={styles.added}>+</span>
          Dòng khác ở {label(right.name)}
        </li>
      </ul>
    </>
  )
}
