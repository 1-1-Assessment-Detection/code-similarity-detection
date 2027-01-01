import { TextLink } from '../../components/ui/Links'
import { StatusLabel } from '../../components/ui/StatusLabel'
import { CellText, Table, TableSkeleton, type Column } from '../../components/ui/Table'
import { formatDateTime } from '../../lib/format'
import { links } from '../../lib/links'
import type { Deployment } from '../../lib/types'

const columns = (showService: boolean): Column<Deployment>[] => [
  {
    key: 'status',
    header: 'Trạng thái',
    width: 170,
    bone: '29%',
    cell: ({ status }) => <StatusLabel status={status} />,
  },
  {
    key: 'message',
    header: 'Nội dung',
    bone: '90%',
    cell: ({ message, service, commit }) => (
      <CellText
        main={message}
        sub={[showService && service, commit].filter(Boolean).join(', ')}
        mono
      />
    ),
  },
  {
    key: 'branch',
    header: 'Nhánh',
    width: 70,
    bone: '65%',
    cell: ({ branch }) => branch ?? 'Không có',
  },
  {
    key: 'at',
    header: 'Deploy lúc',
    width: 130,
    bone: '65%',
    cell: ({ at }) => formatDateTime(at),
  },
  {
    key: 'actions',
    header: 'Thao tác',
    width: 60,
    bone: '65%',
    cell: ({ service }) => (
      <TextLink to={links.serviceLogs(service)} aria-label={`Xem log của ${service}`}>
        Xem log
      </TextLink>
    ),
  },
]

const minWidth = 860

type DeploymentsTableProps = {
  caption: string
  deployments: Deployment[]
  /** Hiện tên service, dùng khi bảng gộp nhiều service. */
  showService?: boolean
}

export function DeploymentsTable({ caption, deployments, showService = false }: DeploymentsTableProps) {
  return (
    <Table
      caption={caption}
      columns={columns(showService)}
      rows={deployments}
      rowKey={({ id }) => id}
      minWidth={minWidth}
    />
  )
}

export function DeploymentsSkeleton() {
  return (
    <TableSkeleton
      caption="Đang tải các lần deploy"
      columns={columns(false)}
      rowCount={4}
      minWidth={minWidth}
    />
  )
}
