import { MessagePanel } from '../../components/blocks/MessagePanel'
import { Table } from '../../components/ui/Table'
import { ClusterLink, ReportHeader, Risk, Score, SectionTitle, TablePagination } from './parts'
import styles from './Report.module.css'
import { usePagination } from './usePagination'
import { useReport } from './useReport'

/** Dùng ở mọi trang cần có ít nhất một cluster. */
export function NoClusters() {
  const { threshold } = useReport()
  return (
    <MessagePanel title="Chưa có cluster nào">
      Không có cặp bài nào giống nhau từ {threshold}% trở lên. Bạn có thể hạ ngưỡng trong phần cài đặt
      báo cáo.
    </MessagePanel>
  )
}

export function ClustersPage() {
  const { clusters, threshold } = useReport()
  const { visible, pagination } = usePagination(clusters, 20)
  const members = clusters.reduce((total, cluster) => total + cluster.members.length, 0)

  return (
    <>
      <ReportHeader />
      <section className={styles.section}>
        <SectionTitle
          title="Cluster"
          description={`${clusters.length} nhóm, ${members} bài. Hai bài chung nhóm khi nối được với nhau qua các cặp từ ${threshold}% trở lên.`}
        />
        {clusters.length === 0 ? (
          <NoClusters />
        ) : (
          <div className={styles.tableCard}>
            <Table
              caption="Các nhóm bài giống nhau"
              rowSize="lg"
              minWidth={760}
              rows={visible}
              rowKey={(row) => String(row.number)}
              columns={[
                { key: 'members', header: 'Bài nộp trong nhóm', cell: (row) => <ClusterLink cluster={row} /> },
                { key: 'score', header: 'Độ giống trung bình', width: 256, cell: (row) => <Score value={row.average} /> },
                { key: 'risk', header: 'Mức nghi vấn cao nhất', width: 196, cell: (row) => <Risk value={row.best} /> },
                {
                  key: 'count',
                  header: 'Số bài',
                  width: 116,
                  sorted: 'descending',
                  cell: (row) => <span className={styles.soft}>{row.members.length} bài</span>,
                },
              ]}
            />
            <TablePagination {...pagination} />
          </div>
        )}
      </section>
    </>
  )
}
