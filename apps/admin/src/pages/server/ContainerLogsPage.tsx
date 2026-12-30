import { useState } from 'react'
import { Navigate, useNavigate, useParams } from 'react-router'
import { DetailHeader } from '../../components/blocks/DetailHeader'
import { LogPanel } from '../../components/blocks/LogPanel'
import { Button } from '../../components/ui/Button'
import { Checkbox } from '../../components/ui/Checkbox'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { SearchInput } from '../../components/ui/SearchInput'
import { foldText, formatClock, formatDate, formatMemory, formatNumber } from '../../lib/format'
import { links } from '../../lib/links'
import { isWithin, timeRangeLabel, timeRangeOptions, type TimeRange } from '../../lib/timeRange'
import type { Container, ContainerLog, LogLevel } from '../../lib/types'
import { containerLogs } from '../../mocks/server'
import { snapshotAt } from '../../mocks/services'
import layout from '../AdminLayout.module.css'
import styles from './ContainerLogsPage.module.css'
import { containerStatus } from './containerStatus'
import { LogDetail } from './LogDetail'
import { levelLabels } from './logLevels'
import { RestartContainerDialog } from './RestartContainerDialog'
import { useServer } from './useServer'

const levelOptions: { value: LogLevel | 'all'; label: string }[] = [
  { value: 'all', label: 'Tất cả' },
  { value: 'error', label: levelLabels.error },
  { value: 'warning', label: levelLabels.warning },
  { value: 'info', label: levelLabels.info },
]

export function ContainerLogsPage() {
  const { name } = useParams()
  const { containers } = useServer()
  const container = containers.find((other) => other.name === name)
  if (!container) return <Navigate to={links.server} replace />
  return (
    <ContainerLogs
      key={container.name}
      container={container}
      names={containers.map((other) => other.name)}
    />
  )
}

function describe({ uptime, cpuPercent, memoryMb, memoryLimitMb }: Container) {
  const usage = `đang dùng ${formatNumber(cpuPercent)}% CPU và ${formatMemory(memoryMb)} / ${formatMemory(memoryLimitMb)} RAM.`
  return uptime ? `Chạy liên tục ${uptime}, ${usage}` : 'Container đang dừng.'
}

function downloadLogs(name: string, logs: ContainerLog[]) {
  const text = logs
    .map(({ at, level, source, message, stackTrace }) =>
      [`${formatDate(at)} ${formatClock(at)} [${levelLabels[level]}] ${source}: ${message}`, stackTrace]
        .filter(Boolean)
        .join('\n'),
    )
    .join('\n')
  const url = URL.createObjectURL(new Blob([text], { type: 'text/plain;charset=utf-8' }))
  const link = document.createElement('a')
  link.href = url
  link.download = `log-${name}.txt`
  link.click()
  URL.revokeObjectURL(url)
}

function ContainerLogs({ container, names }: { container: Container; names: string[] }) {
  const navigate = useNavigate()
  const [level, setLevel] = useState<LogLevel | 'all'>('all')
  const [range, setRange] = useState<TimeRange>('1h')
  const [search, setSearch] = useState('')
  const [following, setFollowing] = useState(true)
  const [selectedId, setSelectedId] = useState<string>()
  const [restarting, setRestarting] = useState(false)
  const { name } = container

  const logs = (containerLogs[name] ?? []).filter(
    (log) =>
      isWithin(log.at, range, snapshotAt) &&
      (level === 'all' || log.level === level) &&
      foldText(log.message).includes(foldText(search.trim())),
  )
  // Chưa chọn dòng nào thì mở sẵn lỗi mới nhất, không có lỗi thì mở dòng mới nhất.
  const selected =
    logs.find((log) => log.id === selectedId) ??
    logs.findLast((log) => log.level === 'error') ??
    logs.at(-1)

  return (
    <div className={layout.page}>
      <DetailHeader
        parent={{ to: links.server, label: 'Máy chủ' }}
        name={name}
        title={`Log của ${name}`}
        status={containerStatus(container)}
        description={describe(container)}
        actions={
          <>
            <Button
              variant="secondary"
              icon="download"
              disabled={logs.length === 0}
              onClick={() => downloadLogs(name, logs)}
            >
              Tải log
            </Button>
            <Button
              variant="secondary"
              icon="rotate-ccw"
              disabled={container.status === 'restarting'}
              onClick={() => setRestarting(true)}
            >
              Khởi động lại
            </Button>
          </>
        }
      />
      <div className={styles.logs}>
        <div className={styles.toolbar}>
          <div className={layout.filters}>
            <FilterSelect
              label="Container"
              options={names.map((value) => ({ value, label: value }))}
              value={name}
              onValueChange={(value) => void navigate(links.containerLogs(value))}
            />
            <FilterSelect
              label="Mức"
              options={levelOptions}
              value={level}
              onValueChange={(value) => setLevel(value as LogLevel | 'all')}
            />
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
          <Checkbox checked={following} onCheckedChange={setFollowing}>
            Theo dõi trực tiếp
          </Checkbox>
        </div>
        <LogPanel
          label={`Log của ${name}`}
          lines={logs.map((log) => ({ ...log, label: levelLabels[log.level] }))}
          selectedId={selected?.id}
          onSelect={setSelectedId}
          follow={following}
          detail={selected && <LogDetail log={selected} />}
        />
        {logs.length > 0 && (
          <p className={layout.note}>
            {logs.length} dòng trong {timeRangeLabel(range)}. Chọn một dòng để xem đầy đủ.
          </p>
        )}
      </div>
      {restarting && <RestartContainerDialog name={name} onClose={() => setRestarting(false)} />}
    </div>
  )
}
