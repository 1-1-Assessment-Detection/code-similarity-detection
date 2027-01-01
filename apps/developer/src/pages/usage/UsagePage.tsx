import { useEffect, useState, type ReactNode } from 'react'
import { ErrorPanel } from '../../components/blocks/ErrorPanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Bevel } from '../../components/ui/Bevel'
import { Button, ButtonLink } from '../../components/ui/Button'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { Segment, SegmentGroup } from '../../components/ui/Segments'
import { Table, type Column } from '../../components/ui/Table'
import { cx } from '../../lib/cx'
import { keysApi, type ApiKey } from '../../lib/keys'
import { links } from '../../lib/links'
import {
  usageApi,
  type EndpointUsage,
  type Usage,
  type UsageFilter,
  type UsageRange,
} from '../../lib/usage'
import { useSubmit } from '../../lib/useSubmit'
import { chartOf, keyCode, keyLabel, type ChartMode } from './chartData'
import { UsageChart } from './UsageChart'
import styles from './UsagePage.module.css'

const all = 'all'
const ranges: { value: UsageRange; label: string }[] = [
  { value: 'today', label: 'Hôm nay' },
  { value: '7d', label: '7 ngày qua' },
  { value: '30d', label: '30 ngày qua' },
]
const defaultFilter: UsageFilter = { range: 'today' }

const formatNumber = (value: number) => value.toLocaleString('vi-VN')

const endpointColumns: Column<EndpointUsage>[] = [
  {
    key: 'endpoint',
    header: 'Endpoint',
    cell: (row) => <code className={styles.endpoint}>{row.endpoint}</code>,
  },
  {
    key: 'requests',
    header: 'Yêu cầu',
    width: 120,
    align: 'end',
    cell: (row) => formatNumber(row.requests),
  },
  {
    key: 'succeeded',
    header: 'Thành công',
    width: 120,
    align: 'end',
    cell: (row) => formatNumber(row.succeeded),
  },
  { key: 'failed', header: 'Lỗi', width: 100, align: 'end', cell: (row) => formatNumber(row.failed) },
]

function saveFile(file: Blob, name: string) {
  const link = document.createElement('a')
  link.href = URL.createObjectURL(file)
  link.download = name
  link.click()
  URL.revokeObjectURL(link.href)
}

type Loaded = {
  usage: Usage
  keys: ApiKey[]
  /** Khóa cấu hình và khóa không có chủ (chỉ admin thấy): không nằm trong `keys`, chỉ biết qua số liệu. */
  otherKeys: Usage['keys']
}

/** Giữ cả khóa đã thấy lần trước, vì khi lọc thì số liệu chỉ còn khóa đang chọn. */
const findOtherKeys = (usage: Usage, keys: ApiKey[], seen: Usage['keys'] = []) => [
  ...seen,
  ...usage.keys.filter(({ id }) => ![...keys, ...seen].some((key) => key.id === id)),
]

export function UsagePage() {
  // Mỗi lần đặt bộ lọc là một object mới, nên đặt lại đúng giá trị cũ vẫn tải lại số liệu.
  const [filter, setFilter] = useState(defaultFilter)
  const [loaded, setLoaded] = useState<Loaded>()
  /** Bộ lọc của lần tải gần nhất đã xong, dù được hay lỗi. */
  const [settled, setSettled] = useState<{ filter: UsageFilter; failed: boolean }>()

  const { pending: exporting, error: exportError, submit } = useSubmit()

  useEffect(() => {
    let active = true // đổi bộ lọc khi chưa tải xong thì bỏ kết quả cũ
    Promise.all([usageApi.get(filter), keysApi.listAll()]).then(
      ([usage, keys]) => {
        if (!active) return
        setLoaded((last) => ({
          usage,
          keys,
          otherKeys: findOtherKeys(usage, keys, last?.otherKeys),
        }))
        setSettled({ filter, failed: false })
      },
      () => {
        if (active) setSettled({ filter, failed: true })
      },
    )
    return () => {
      active = false
    }
  }, [filter])

  async function exportCsv() {
    const { range, keyId } = filter
    const key = keyId ? `-${keyCode(keyId, allKeys)}` : ''
    saveFile(await usageApi.exportCsv(filter), `nhat-ky-api-${range}${key}.csv`)
  }

  const loading = settled?.filter !== filter
  const allKeys = loaded?.keys ?? []

  function renderContent() {
    if (!loading && settled.failed) {
      return (
        <ErrorPanel title="Chưa tải được mức dùng" onRetry={() => setFilter({ ...filter })}>
          Các khóa đang dùng vẫn hoạt động. Kiểm tra kết nối mạng rồi thử lại.
        </ErrorPanel>
      )
    }
    if (!loaded) return <UsageSkeleton />
    const { requests, submissions_processed, ai_tokens } = loaded.usage.totals
    return (
      <div className={cx(styles.content, loading && styles.reloading)} aria-busy={loading}>
        {requests || submissions_processed || ai_tokens ? <UsageReport {...loaded} /> : <NoUsage />}
      </div>
    )
  }

  return (
    <div className={styles.page}>
      <PageHeader
        title="Mức dùng API"
        description="Giờ hiển thị theo GMT+7."
        action={
          <ButtonLink to={links.docs} variant="secondary" icon="book-open">
            Xem tài liệu API
          </ButtonLink>
        }
      />

      <div className={styles.filters}>
        <FilterSelect
          label="Thời gian"
          options={ranges}
          value={filter.range}
          onValueChange={(range) => setFilter({ ...filter, range: range as UsageRange })}
        />
        <FilterSelect
          label="Khóa API"
          options={[
            { value: all, label: 'Tất cả' },
            ...allKeys.map(({ id, name, revoked_at }) => ({
              value: id,
              label: keyLabel({ id, name, revoked: revoked_at !== null }, allKeys),
            })),
            ...(loaded?.otherKeys ?? []).map((key) => ({
              value: key.id,
              label: keyLabel(key, allKeys),
            })),
          ]}
          value={filter.keyId ?? all}
          onValueChange={(id) => setFilter({ ...filter, keyId: id === all ? undefined : id })}
        />
        <Button variant="text" onClick={() => setFilter({ ...defaultFilter })}>
          Xóa bộ lọc
        </Button>
        <Button
          icon="download"
          className={styles.export}
          disabled={exporting}
          onClick={() => void submit(exportCsv)}
        >
          Xuất CSV
        </Button>
      </div>
      {exportError && (
        <p role="alert" className={styles.exportError}>
          Chưa xuất được CSV. {exportError}
        </p>
      )}

      {renderContent()}
    </div>
  )
}

function UsageReport({ usage, keys }: Pick<Loaded, 'usage' | 'keys'>) {
  const [mode, setMode] = useState<ChartMode>('key')
  const byHour = usage.bucket === 'hour'
  const title = `Yêu cầu API theo ${byHour ? 'giờ' : 'ngày'}`

  return (
    <>
      <Overview
        totals={{
          requests: formatNumber(usage.totals.requests),
          submissions: formatNumber(usage.totals.submissions_processed),
          tokens: formatNumber(usage.totals.ai_tokens),
        }}
      >
        <div className={styles.chartHead}>
          <h2 className={styles.heading}>{title}</h2>
          <SegmentGroup role="group" aria-label="Cách chia cột">
            <Segment active={mode === 'key'} onClick={() => setMode('key')}>
              Theo khóa
            </Segment>
            <Segment active={mode === 'endpoint'} onClick={() => setMode('endpoint')}>
              Theo loại
            </Segment>
          </SegmentGroup>
        </div>
        <UsageChart
          caption={`${title} và theo ${mode === 'key' ? 'khóa' : 'loại'}`}
          timeHeader={byHour ? 'Giờ' : 'Ngày'}
          {...chartOf(usage, keys, mode)}
        />
      </Overview>

      <section className={styles.endpoints}>
        <h2 className={styles.heading}>Theo endpoint</h2>
        <Table
          caption="Số yêu cầu theo endpoint"
          columns={endpointColumns}
          rows={usage.endpoints}
          rowKey={(row) => row.endpoint}
          minWidth={680}
        />
      </section>
    </>
  )
}

type OverviewProps = {
  totals: { requests: ReactNode; submissions: ReactNode; tokens: ReactNode }
  /** Phần biểu đồ. */
  children: ReactNode
}

function Overview({ totals, children }: OverviewProps) {
  const stats = [
    { label: 'Yêu cầu API', value: totals.requests, unit: 'yêu cầu' },
    { label: 'Bài nộp đã xử lý', value: totals.submissions, unit: 'bài' },
    { label: 'Token AI', value: totals.tokens, unit: 'token' },
  ]
  return (
    <div className={styles.overview}>
      <dl className={styles.stats}>
        {stats.map(({ label, value, unit }) => (
          <div key={label} className={styles.stat}>
            <dt className={styles.statLabel}>{label}</dt>
            <dd className={styles.statValue}>
              <span className={styles.statNumber}>{value}</span>
              <span className={styles.statUnit}>{unit}</span>
            </dd>
          </div>
        ))}
      </dl>
      <hr className={styles.rule} />
      <section className={styles.chart}>{children}</section>
    </div>
  )
}

/** Lần tải đầu tiên. Những lần sau giữ số liệu cũ, làm mờ tới khi có số mới. */
function UsageSkeleton() {
  const bone = <span className={styles.boneNumber} />
  return (
    <div className={styles.content} aria-busy>
      <Overview totals={{ requests: bone, submissions: bone, tokens: bone }}>
        <h2 className={styles.heading}>Yêu cầu API theo giờ</h2>
        <div className={styles.boneChart} />
      </Overview>
    </div>
  )
}

function NoUsage() {
  return (
    <Bevel className={styles.empty}>
      <h2 className={styles.emptyTitle}>Chưa có yêu cầu nào</h2>
      <p className={styles.emptyText}>
        Không có lượt gọi API nào trong khoảng thời gian và khóa đang chọn. Hãy thử chọn khoảng thời
        gian dài hơn hoặc khóa khác.
      </p>
    </Bevel>
  )
}
