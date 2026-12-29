import { useParams } from 'react-router'
import { Table } from '../../components/ui/Table'
import { Tab, TabList, TabPanel, Tabs } from '../../components/ui/Tabs'
import { formatPercent } from '../../lib/format'
import type { Cluster } from '../../lib/report'
import { cx } from '../../lib/cx'
import styles from './Heatmap.module.css'
import { NotInReport } from './NotInReport'
import { CompareLink } from './pairColumns'
import { Card, ClusterGraphCard, DetailHeader, Score, SubmissionLink, TablePagination, TimelineCard } from './parts'
import reportStyles from './Report.module.css'
import { usePagination } from './usePagination'
import { useReport } from './useReport'

export function ClusterPage() {
  const { clusterNumber } = useParams()
  const { clusters, threshold, paths } = useReport()
  const cluster = clusters.find((item) => String(item.number) === clusterNumber)

  if (!cluster) {
    return <NotInReport title="Không có cluster này" to={paths.page('clusters')} action="Xem các cluster" />
  }
  return (
    <div className={reportStyles.detailPage}>
      <DetailHeader
        parent={{ to: paths.page('clusters'), label: 'So theo cluster' }}
        title={`Cluster ${cluster.number}`}
        current={`Cluster ${cluster.number}`}
        best={cluster.best}
        description={`${cluster.members.length} bài trong nhóm này. Mỗi bài giống ít nhất một bài khác từ ${threshold}% trở lên.`}
      />
      <div className={reportStyles.detail}>
        <div className={reportStyles.column}>
          <Members cluster={cluster} />
          <TimelineCard />
        </div>
        <div className={reportStyles.column}>
          <ClusterGraphCard cluster={cluster} />
          <Heatmap cluster={cluster} />
        </div>
      </div>
    </div>
  )
}

function Members({ cluster }: { cluster: Cluster }) {
  const { label } = useReport()
  const members = usePagination(cluster.members, 10)
  const pairs = usePagination(cluster.pairs, 10)
  return (
    <Tabs defaultValue="members" className={reportStyles.tableCard}>
      <div className={reportStyles.tableTabs}>
        <TabList aria-label="Nội dung cluster" className={reportStyles.tabs}>
          <Tab value="members">Bài nộp ({cluster.members.length})</Tab>
          <Tab value="pairs">Cặp ({cluster.pairs.length})</Tab>
        </TabList>
      </div>
      <TabPanel value="members">
        <Table
          caption="Bài nộp trong cluster"
          rowSize="sm"
          rows={members.visible}
          rowKey={(row) => row.name}
          columns={[
            { key: 'name', header: 'Bài nộp', cell: (row) => <SubmissionLink submission={row} /> },
            {
              key: 'score',
              header: 'Giống cao nhất',
              width: 256,
              sorted: 'descending',
              cell: (row) => <Score value={row.best} />,
            },
          ]}
        />
        <TablePagination {...members.pagination} />
      </TabPanel>
      <TabPanel value="pairs">
        <Table
          caption="Các cặp trong cluster"
          rowSize="sm"
          minWidth={560}
          rows={pairs.visible}
          rowKey={(row) => `${row.a.number}-${row.b.number}`}
          columns={[
            {
              key: 'pair',
              header: 'Hai bài',
              cell: (row) => (
                <span className={reportStyles.strong}>
                  {label(row.a.name)} và {label(row.b.name)}
                </span>
              ),
            },
            {
              key: 'score',
              header: 'Độ giống',
              width: 256,
              sorted: 'descending',
              cell: (row) => <Score value={row.similarity} />,
            },
            { key: 'action', header: '', label: 'Thao tác', width: 96, cell: (row) => <CompareLink a={row.a} b={row.b} /> },
          ]}
        />
        <TablePagination {...pairs.pagination} />
      </TabPanel>
    </Tabs>
  )
}

function shadeOf(similarity: number) {
  if (similarity >= 85) return styles.shade4
  if (similarity >= 70) return styles.shade3
  return similarity >= 50 ? styles.shade2 : styles.shade1
}

function Heatmap({ cluster }: { cluster: Cluster }) {
  const { report, label } = useReport()
  const { members } = cluster
  // Lấy cả cặp dưới ngưỡng, vì hai bài chung nhóm có thể chỉ nối với nhau qua bài thứ ba.
  const scores = new Map(
    report.pairs.map((pair) => [`${pair.a.number}-${pair.b.number}`, pair.similarity]),
  )
  const scoreOf = (x: number, y: number) => scores.get(`${Math.min(x, y)}-${Math.max(x, y)}`) ?? 0

  return (
    <Card title="Bản đồ nhiệt" description="Độ giống giữa các cặp trong nhóm. Ô càng đậm càng giống.">
      <div className={styles.scroller}>
        <table className={styles.heatmap}>
          <caption className="visually-hidden">Độ giống giữa các cặp trong nhóm</caption>
          <tbody>
            {members.map((row) => (
              <tr key={row.number}>
                <th scope="row">{label(row.name)}</th>
                {members.map((column) => {
                  if (row === column) {
                    return (
                      <td key={column.number} className={styles.same}>
                        Cùng bài
                      </td>
                    )
                  }
                  const score = scoreOf(row.number, column.number)
                  return (
                    <td
                      key={column.number}
                      className={cx(shadeOf(score))}
                      title={`${label(row.name)} và ${label(column.name)}: ${formatPercent(score)}`}
                    >
                      {formatPercent(score)}
                    </td>
                  )
                })}
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr>
              <td />
              {members.map((member) => (
                <th key={member.number} scope="col">
                  {label(member.name)}
                </th>
              ))}
            </tr>
          </tfoot>
        </table>
      </div>
    </Card>
  )
}
