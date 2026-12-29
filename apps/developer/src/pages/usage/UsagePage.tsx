import { useState } from 'react'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Button, ButtonLink } from '../../components/ui/Button'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { Segment, SegmentGroup } from '../../components/ui/Segments'
import { Table, type Column } from '../../components/ui/Table'
import { links } from '../../lib/links'
import { mockUsage, type EndpointUsage } from '../../mock/usage'
import { UsageChart } from './UsageChart'
import styles from './UsagePage.module.css'

const all = 'all'
const ranges = [{ value: 'today', label: 'Hôm nay' }]

const endpointColumns: Column<EndpointUsage>[] = [
  {
    key: 'endpoint',
    header: 'Endpoint',
    cell: (row) => <code className={styles.endpoint}>{row.endpoint}</code>,
  },
  { key: 'requests', header: 'Yêu cầu', width: 120, align: 'end', cell: (row) => row.requests },
  { key: 'succeeded', header: 'Thành công', width: 120, align: 'end', cell: (row) => row.succeeded },
  { key: 'failed', header: 'Lỗi', width: 100, align: 'end', cell: (row) => row.failed },
]

export function UsagePage() {
  // Bộ lọc mới chọn được, chưa đổi số liệu: design chỉ có một bộ số liệu.
  const [range, setRange] = useState('today')
  const [keyId, setKeyId] = useState(all)

  return (
    <div className={styles.page}>
      <PageHeader
        title="Mức dùng API"
        description="Giờ hiển thị theo GMT+7, dữ liệu có thể trễ tối đa 5 phút."
        action={
          <ButtonLink to={links.docs} variant="secondary" icon="book-open">
            Xem tài liệu API
          </ButtonLink>
        }
      />

      <div className={styles.filters}>
        <FilterSelect label="Thời gian" options={ranges} value={range} onValueChange={setRange} />
        <FilterSelect
          label="Khóa API"
          options={[
            { value: all, label: 'Tất cả' },
            ...mockUsage.keys.map((key) => ({ value: key.id, label: key.name })),
          ]}
          value={keyId}
          onValueChange={setKeyId}
        />
        <Button
          variant="text"
          onClick={() => {
            setRange('today')
            setKeyId(all)
          }}
        >
          Xóa bộ lọc
        </Button>
        {/* Chưa có thiết kế cho tệp CSV nên bấm chưa có tác dụng. */}
        <Button icon="download" className={styles.export}>
          Xuất CSV
        </Button>
      </div>

      <div className={styles.overview}>
        <dl className={styles.stats}>
          {mockUsage.totals.map(({ label, value, unit }) => (
            <div key={label} className={styles.stat}>
              <dt className={styles.statLabel}>{label}</dt>
              <dd className={styles.statValue}>
                <span className={styles.statNumber}>{value.toLocaleString('vi-VN')}</span>
                <span className={styles.statUnit}>{unit}</span>
              </dd>
            </div>
          ))}
        </dl>
        <hr className={styles.rule} />
        <section className={styles.chart}>
          <div className={styles.chartHead}>
            <h2 className={styles.heading}>Yêu cầu API theo giờ</h2>
            <SegmentGroup role="group" aria-label="Cách chia cột">
              <Segment active>Theo khóa</Segment>
              {/* Chưa có thiết kế cho biểu đồ theo loại nên bấm chưa có tác dụng. */}
              <Segment active={false}>Theo loại</Segment>
            </SegmentGroup>
          </div>
          <UsageChart series={mockUsage.series} hours={mockUsage.hours} />
        </section>
      </div>

      <section className={styles.endpoints}>
        <h2 className={styles.heading}>Theo endpoint</h2>
        <Table
          caption="Số yêu cầu theo endpoint"
          columns={endpointColumns}
          rows={mockUsage.endpoints}
          rowKey={(row) => row.endpoint}
          minWidth={680}
        />
      </section>
    </div>
  )
}
