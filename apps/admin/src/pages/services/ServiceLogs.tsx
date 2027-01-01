import { useState, type ReactNode } from 'react'
import { LogPanel } from '../../components/blocks/LogPanel'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { SearchInput } from '../../components/ui/SearchInput'
import { foldText } from '../../lib/format'
import { isWithin, timeRangeLabel, timeRangeOptions, type TimeRange } from '../../lib/timeRange'
import type { HttpLog, LogLevel } from '../../lib/types'
import { httpLogs, snapshotAt } from '../../mocks/services'
import layout from '../AdminLayout.module.css'
import styles from './ServicePage.module.css'

const kindOptions = [
  { value: 'http', label: 'HTTP' },
  { value: 'app', label: 'Ứng dụng' },
  { value: 'build', label: 'Build' },
]

// Chừa đủ chỗ cho đường dẫn dài, để cột thời gian thẳng hàng.
const requestWidth = 48

const levelOf = (status: number): LogLevel =>
  status >= 500 ? 'error' : status >= 400 ? 'warning' : 'info'

const messageOf = ({ method, path, durationMs }: HttpLog) =>
  `${`${method} ${path} `.padEnd(requestWidth)}${durationMs} ms`

type ServiceLogsProps = {
  name: string
  /** Hàng thẻ chuyển, nằm cùng dòng với bộ lọc. */
  tabs: ReactNode
}

export function ServiceLogs({ name, tabs }: ServiceLogsProps) {
  const [kind, setKind] = useState('http')
  const [range, setRange] = useState<TimeRange>('1h')
  const [search, setSearch] = useState('')

  // Dữ liệu mẫu chỉ có log HTTP.
  const logs = kind === 'http' ? (httpLogs[name] ?? []) : []
  const lines = logs
    .filter((log) => isWithin(log.at, range, snapshotAt))
    .map((log) => ({
      id: log.id,
      at: log.at,
      level: levelOf(log.status),
      label: String(log.status),
      message: messageOf(log),
    }))
    .filter(({ label, message }) => foldText(`${label} ${message}`).includes(foldText(search.trim())))

  return (
    <>
      <div className={styles.toolbar}>
        {tabs}
        <div className={layout.filters}>
          <FilterSelect label="Loại log" options={kindOptions} value={kind} onValueChange={setKind} />
          <FilterSelect
            label="Thời gian"
            options={timeRangeOptions}
            value={range}
            onValueChange={(value) => setRange(value as TimeRange)}
          />
          <SearchInput
            label="Tìm trong log"
            className={styles.search}
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </div>
      </div>
      <LogPanel label={`Log của ${name}`} lines={lines} follow />
      {lines.length > 0 && (
        <p className={layout.note}>
          {lines.length} yêu cầu trong {timeRangeLabel(range)}. Dòng mới nhất ở dưới cùng.
        </p>
      )}
    </>
  )
}
