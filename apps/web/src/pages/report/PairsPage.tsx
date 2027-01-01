import { useState } from 'react'
import { useSearchParams } from 'react-router'
import { MessagePanel } from '../../components/blocks/MessagePanel'
import { SearchInput } from '../../components/ui/SearchInput'
import { Table } from '../../components/ui/Table'
import { Tab, TabList, TabPanel, Tabs } from '../../components/ui/Tabs'
import { cx } from '../../lib/cx'
import { formatPercent } from '../../lib/format'
import { readAiReview, type Pair } from '../../lib/report'
import { linkRows } from './linkRows'
import { matches } from './matches'
import { AiLevel, CompareLink, pairColumns } from './pairColumns'
import { ReportHeader, SectionTitle, TablePagination } from './parts'
import styles from './Report.module.css'
import { usePagination } from './usePagination'
import { useReport } from './useReport'

export function PairsPage() {
  const { report, threshold, label } = useReport()
  // Giữ thẻ đang xem trên địa chỉ, để quay lại từ trang so sánh vẫn đúng chỗ.
  const [params, setParams] = useSearchParams()
  const tab = params.get('tab') === 'ai' ? 'ai' : 'ranking'
  const [query, setQuery] = useState('')

  const ranking = report.pairs.filter(
    (pair) =>
      pair.similarity >= threshold &&
      (matches(label(pair.a.name), query) || matches(label(pair.b.name), query)),
  )
  const reviewed = report.pairs.filter((pair) => pair.source.ai_status !== 'skipped')

  return (
    <>
      <ReportHeader />
      <Tabs
        value={tab}
        onValueChange={(next) => setParams(next === 'ai' ? { tab: next } : {}, { replace: true })}
        className={styles.section}
      >
        <div className={styles.sectionTitle}>
          <TabList aria-label="Cách xem các cặp bài" className={styles.tabs}>
            <Tab value="ranking">Bảng xếp hạng</Tab>
            <Tab value="ai">Code trùng theo AI ({reviewed.length})</Tab>
          </TabList>
          {tab === 'ranking' ? (
            <SearchInput
              label="Tìm theo tên bài"
              className={styles.search}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
            />
          ) : (
            <p>{reviewed.length} cặp được gửi AI đánh giá, xếp theo độ giống giảm dần</p>
          )}
        </div>
        <TabPanel value="ranking" className={styles.tabPanel}>
          <SectionTitle
            title="Cặp bài"
            description={`Mỗi cặp là hai bài được so với nhau để tìm đoạn mã trùng. Đang hiện các cặp từ ${threshold}% trở lên.`}
          />
          <PairTable pairs={ranking} empty="Không có cặp nào khớp." />
        </TabPanel>
        <TabPanel value="ai">
          {reviewed.length === 0 ? (
            <MessagePanel title="Không có cặp nào được gửi AI">
              AI chỉ đánh giá các cặp mà thuật toán chưa đủ chắc chắn.
            </MessagePanel>
          ) : (
            <Table
              caption="Nhận định của AI"
              rowSize="text"
              minWidth={640}
              rows={reviewed}
              rowKey={(pair) => `${pair.a.number}-${pair.b.number}`}
              columns={[
                {
                  key: 'pair',
                  header: 'Hai bài',
                  width: 212,
                  cell: (pair) => (
                    <>
                      <p className={styles.strong}>
                        {label(pair.a.name)} và {label(pair.b.name)}
                      </p>
                      <p className={styles.label}>
                        Thuật toán {formatPercent(pair.similarity)}
                        {pair.source.ai_score !== null && ` · AI ${pair.source.ai_score}%`}
                      </p>
                    </>
                  ),
                },
                { key: 'level', header: 'AI đánh giá', width: 116, cell: (pair) => <AiLevel pair={pair} /> },
                { key: 'verdict', header: 'Nhận định của AI', cell: (pair) => <Verdict pair={pair} /> },
                { key: 'action', header: 'Chi tiết', width: 88, cell: (pair) => <CompareLink a={pair.a} b={pair.b} /> },
              ]}
            />
          )}
        </TabPanel>
      </Tabs>
    </>
  )
}

function Verdict({ pair }: { pair: Pair }) {
  const { maskText } = useReport()
  const review = readAiReview(pair.source)
  if (review.state === 'done') return maskText(review.text)
  return (
    <span className={styles.muted}>
      {review.state === 'loading'
        ? 'AI đang đánh giá cặp này, kết quả tự hiện khi xong.'
        : 'AI chưa đánh giá được cặp này.'}
    </span>
  )
}

export function PairTable({ pairs, empty, pageSize = 20 }: { pairs: Pair[]; empty: string; pageSize?: number }) {
  const { paths } = useReport()
  const { visible, pagination } = usePagination(pairs, pageSize)
  return (
    <div className={cx(styles.tableCard, styles.rowLinks)}>
      <Table
        caption="Các cặp bài giống nhau"
        minWidth={1048}
        rows={visible}
        rowKey={(pair) => `${pair.a.number}-${pair.b.number}`}
        columns={linkRows(pairColumns, (pair) => paths.compare(pair.a, pair.b), ['left', 'right'])}
      />
      {pairs.length === 0 && <p className={styles.empty}>{empty}</p>}
      <TablePagination {...pagination} />
    </div>
  )
}
