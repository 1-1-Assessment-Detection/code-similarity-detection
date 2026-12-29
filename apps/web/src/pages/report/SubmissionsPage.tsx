import { useState } from 'react'
import { SearchInput } from '../../components/ui/SearchInput'
import { Table } from '../../components/ui/Table'
import { cx } from '../../lib/cx'
import { linkRows } from './linkRows'
import { matches } from './matches'
import { ReportHeader, Risk, Score, SectionTitle, SkippedNote, SubmissionLink, TablePagination } from './parts'
import styles from './Report.module.css'
import { usePagination } from './usePagination'
import { useReport } from './useReport'

export function SubmissionsPage() {
  const { report, label, paths } = useReport()
  const [query, setQuery] = useState('')
  const rows = report.submissions.filter((item) => matches(label(item.name), query))
  const { visible, pagination } = usePagination(rows, 20)

  return (
    <>
      <ReportHeader />
      <section className={styles.section}>
        <SectionTitle
          title="Bài nộp"
          description="Tất cả bài đã phân tích, kèm độ giống cao nhất của từng bài."
          aside={
            <SearchInput
              label="Tìm bài nộp"
              className={styles.search}
              value={query}
              onChange={(event) => setQuery(event.target.value)}
            />
          }
        />
        <div className={cx(styles.tableCard, styles.rowLinks)}>
          <Table
            caption="Tất cả bài đã phân tích"
            minWidth={560}
            rows={visible}
            rowKey={(row) => row.name}
            columns={linkRows(
              [
                { key: 'name', header: 'Bài nộp', cell: (row) => <SubmissionLink submission={row} /> },
                {
                  key: 'score',
                  header: 'Giống cao nhất',
                  width: 256,
                  sorted: 'descending',
                  cell: (row) => <Score value={row.best} />,
                },
                { key: 'risk', header: 'Mức nghi vấn', width: 176, cell: (row) => <Risk value={row.best} /> },
              ],
              paths.submission,
              ['name'],
            )}
          />
          {rows.length === 0 && <p className={styles.empty}>Không có bài nào khớp với từ khóa.</p>}
          <TablePagination {...pagination} />
        </div>
        {report.unmatched > 0 && (
          <p className={styles.note}>
            {report.unmatched} bài không giống bài nào khác nên không nằm trong bảng.
          </p>
        )}
        <SkippedNote />
      </section>
    </>
  )
}
