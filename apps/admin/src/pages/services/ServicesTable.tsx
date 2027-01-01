import { RowActions } from '../../components/blocks/RowActions'
import { TextLink } from '../../components/ui/Links'
import { StatusLabel } from '../../components/ui/StatusLabel'
import { CellText, Table, TableSkeleton, type Column } from '../../components/ui/Table'
import { UsageBar } from '../../components/ui/UsageBar'
import { formatMemory, formatNumber, formatShortDateTime } from '../../lib/format'
import { links } from '../../lib/links'
import { isNearLimit, type Service } from '../../lib/types'
import { deployments } from '../../mocks/services'

/** "fix(developer): Nối trang (#79)" -> "Nối trang" */
const shortMessage = (message: string) =>
  message.replace(/^\w+(\([^)]*\))?: /, '').replace(/ \(#\d+\)$/, '')

function CurrentDeployment({ service }: { service: string }) {
  const current = deployments.find(
    (deployment) => deployment.service === service && deployment.status === 'running',
  )
  if (!current) return 'Chưa có'
  const at = formatShortDateTime(current.at)
  return (
    <CellText
      main={shortMessage(current.message)}
      sub={current.commit ? `${at}, bản ${current.commit}` : at}
    />
  )
}

const columns = (onRestart: (name: string) => void): Column<Service>[] => [
  {
    key: 'name',
    header: 'Service',
    bone: '44%',
    cell: ({ name, domain }) => (
      <CellText
        main={
          <TextLink to={links.service(name)} plain>
            {name}
          </TextLink>
        }
        sub={domain}
        strong
        tight
      />
    ),
  },
  {
    key: 'status',
    header: 'Trạng thái',
    width: 144,
    bone: '65%',
    cell: ({ status }) => <StatusLabel status={status} />,
  },
  {
    key: 'current',
    header: 'Bản đang chạy',
    width: 204,
    bone: '71%',
    cell: ({ name }) => <CurrentDeployment service={name} />,
  },
  {
    key: 'cpu',
    header: 'CPU',
    width: 116,
    bone: '65%',
    cell: ({ cpu, cpuLimit }) => `${formatNumber(cpu, 2)} / ${cpuLimit} vCPU`,
  },
  {
    key: 'memory',
    header: 'RAM',
    width: 124,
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
    key: 'requests',
    header: 'Yêu cầu 1 giờ',
    width: 84,
    align: 'end',
    bone: '65%',
    cell: ({ requests }) => formatNumber(requests),
  },
  {
    key: 'actions',
    header: 'Thao tác',
    width: 120,
    indent: true,
    bone: '60%',
    cell: ({ name, status }) => (
      <RowActions
        name={name}
        logsTo={links.serviceLogs(name)}
        restarting={status === 'restarting'}
        onRestart={() => onRestart(name)}
      />
    ),
  },
]

const minWidth = 1040

type ServicesTableProps = { services: Service[]; onRestart: (name: string) => void }

export function ServicesTable({ services, onRestart }: ServicesTableProps) {
  return (
    <Table
      caption="Các service trên Railway"
      columns={columns(onRestart)}
      rows={services}
      rowKey={({ name }) => name}
      minWidth={minWidth}
    />
  )
}

export function ServicesSkeleton() {
  return (
    <TableSkeleton
      caption="Đang tải các service"
      columns={columns(() => undefined)}
      rowCount={3}
      minWidth={minWidth}
    />
  )
}
