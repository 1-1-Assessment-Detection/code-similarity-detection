import { RowActions } from '../../components/blocks/RowActions'
import { StatusLabel } from '../../components/ui/StatusLabel'
import { CellText, Table, TableSkeleton, type Column } from '../../components/ui/Table'
import { UsageBar } from '../../components/ui/UsageBar'
import { formatMemory, formatNumber, formatTime } from '../../lib/format'
import { links } from '../../lib/links'
import { isNearLimit, type Container } from '../../lib/types'
import { containerStatus } from './containerStatus'

function since({ uptime, stoppedAt }: Container) {
  if (stoppedAt) return `Dừng lúc ${formatTime(stoppedAt)}`
  return uptime && `${uptime} liên tục`
}

const columns = (onRestart: (name: string) => void): Column<Container>[] => [
  {
    key: 'name',
    header: 'Container',
    bone: '68%',
    cell: ({ name, image }) => <CellText main={name} sub={image} strong mono />,
  },
  {
    key: 'status',
    header: 'Trạng thái',
    width: 160,
    bone: '65%',
    cell: (container) => (
      <CellText main={<StatusLabel status={containerStatus(container)} />} sub={since(container)} />
    ),
  },
  {
    key: 'cpu',
    header: 'CPU',
    width: 120,
    bone: '65%',
    cell: ({ cpuPercent }) => (
      <UsageBar text={`${formatNumber(cpuPercent)}%`} ratio={cpuPercent / 100} />
    ),
  },
  {
    key: 'memory',
    header: 'RAM',
    width: 140,
    bone: '65%',
    cell: ({ memoryMb, memoryLimitMb }) => (
      <UsageBar
        text={`${formatMemory(memoryMb)} / ${formatMemory(memoryLimitMb)}`}
        ratio={memoryMb / memoryLimitMb}
        high={isNearLimit(memoryMb, memoryLimitMb)}
      />
    ),
  },
  {
    key: 'network',
    header: 'Mạng nhận / gửi',
    width: 130,
    bone: '65%',
    cell: ({ receivedMb, sentMb }) => `${formatMemory(receivedMb)} / ${formatMemory(sentMb)}`,
  },
  {
    key: 'actions',
    header: 'Thao tác',
    width: 104,
    bone: '65%',
    cell: ({ name, status }) => (
      <RowActions
        name={name}
        logsTo={links.containerLogs(name)}
        restarting={status === 'restarting'}
        onRestart={() => onRestart(name)}
      />
    ),
  },
]

const minWidth = 1000

type ContainersTableProps = { containers: Container[]; onRestart: (name: string) => void }

export function ContainersTable({ containers, onRestart }: ContainersTableProps) {
  return (
    <Table
      caption="Container trên máy này"
      columns={columns(onRestart)}
      rows={containers}
      rowKey={({ name }) => name}
      minWidth={minWidth}
    />
  )
}

export function ContainersSkeleton() {
  return (
    <TableSkeleton
      caption="Đang tải các container"
      columns={columns(() => undefined)}
      rowCount={5}
      minWidth={minWidth}
    />
  )
}
