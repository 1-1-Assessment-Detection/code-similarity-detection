import { useState } from 'react'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Pagination } from '../../components/blocks/Pagination'
import { Button } from '../../components/ui/Button'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { TextLink } from '../../components/ui/Links'
import type { PageSize } from '../../components/ui/PageSizeSelect'
import { RoleBadge } from '../../components/ui/RoleBadge'
import { SearchInput } from '../../components/ui/SearchInput'
import { StatusLabel } from '../../components/ui/StatusLabel'
import { CellText, Table, TableSkeleton, type Column } from '../../components/ui/Table'
import { foldText, formatDate, formatNumber } from '../../lib/format'
import { links } from '../../lib/links'
import {
  accountStatus,
  roleLabels,
  signInLabels,
  type Account,
  type AccountStatus,
  type Role,
} from '../../lib/types'
import { useAdminData } from '../../mocks/data'
import { useMockView } from '../../mocks/useMockView'
import layout from '../AdminLayout.module.css'
import styles from './AccountsPage.module.css'

const columns: Column<Account>[] = [
  {
    key: 'name',
    header: 'Tài khoản',
    bone: '57%',
    cell: ({ name, email }) => <CellText main={name} sub={email} strong tight />,
  },
  {
    key: 'role',
    header: 'Vai trò',
    width: 120,
    bone: '65%',
    cell: ({ role }) => <RoleBadge role={role} />,
  },
  {
    key: 'signIn',
    header: 'Đăng nhập bằng',
    width: 150,
    bone: '65%',
    cell: ({ signIn }) => signInLabels[signIn],
  },
  {
    key: 'status',
    header: 'Trạng thái',
    width: 156,
    bone: '65%',
    cell: (account) => <StatusLabel status={accountStatus(account)} />,
  },
  {
    key: 'scans',
    header: 'Lượt quét',
    width: 68,
    align: 'end',
    bone: '65%',
    cell: ({ scanCount }) => formatNumber(scanCount),
  },
  {
    key: 'keys',
    header: 'Khóa API',
    width: 64,
    align: 'end',
    bone: '65%',
    cell: ({ keys }) => keys.length,
  },
  {
    key: 'createdAt',
    header: 'Ngày tạo',
    width: 106,
    indent: true,
    bone: '59%',
    cell: ({ createdAt }) => formatDate(createdAt),
  },
  {
    key: 'open',
    header: 'Mở chi tiết',
    headerHidden: true,
    width: 48,
    align: 'end',
    bone: '65%',
    cell: ({ id, name }) => (
      <TextLink to={links.account(id)} aria-label={`Mở tài khoản ${name}`}>
        Mở
      </TextLink>
    ),
  },
]

const minWidth = 960

type RoleFilter = Role | 'all'
type StatusFilter = AccountStatus | 'all'

const roleOptions: { value: RoleFilter; label: string }[] = [
  { value: 'all', label: 'Tất cả' },
  { value: 'user', label: roleLabels.user },
  { value: 'developer', label: roleLabels.developer },
  { value: 'admin', label: roleLabels.admin },
]

const statusOptions: { value: StatusFilter; label: string }[] = [
  { value: 'all', label: 'Tất cả' },
  { value: 'active', label: 'Đang dùng' },
  { value: 'suspended', label: 'Tạm ngưng' },
  { value: 'unverified', label: 'Chưa xác minh email' },
]

const labelOf = (options: { value: string; label: string }[], value: string) =>
  options.find((option) => option.value === value)?.label

const noFilter: { search: string; role: RoleFilter; status: StatusFilter } = {
  search: '',
  role: 'all',
  status: 'all',
}

/** "Thử tìm bằng email, hoặc bỏ lọc vai trò Quản trị." Chỉ nhắc tới bộ lọc đang bật. */
function noMatchHint({ search, role, status }: typeof noFilter) {
  const filters = [
    role !== 'all' && `vai trò ${labelOf(roleOptions, role)}`,
    status !== 'all' && `trạng thái ${labelOf(statusOptions, status)}`,
  ].filter(Boolean)
  const clearFilters = filters.length > 0 && `bỏ lọc ${filters.join(' và ')}`
  return `Thử ${[search.trim() && 'tìm bằng email', clearFilters].filter(Boolean).join(', hoặc ')}.`
}

export function AccountsPage() {
  const { accounts } = useAdminData()
  const { loading } = useMockView()
  const [filter, setFilter] = useState(noFilter)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState<PageSize>(10)

  function changeFilter(change: Partial<typeof noFilter>) {
    setFilter((current) => ({ ...current, ...change }))
    setPage(1)
  }

  const search = foldText(filter.search.trim())
  const matches = accounts.filter(
    (account) =>
      (foldText(account.name).includes(search) || foldText(account.email).includes(search)) &&
      (filter.role === 'all' || account.role === filter.role) &&
      (filter.status === 'all' || accountStatus(account) === filter.status),
  )
  const filtering = search !== '' || filter.role !== 'all' || filter.status !== 'all'
  const rows =
    pageSize === 'all' ? matches : matches.slice((page - 1) * pageSize, page * pageSize)

  function renderList() {
    if (loading) {
      return (
        <TableSkeleton
          caption="Đang tải danh sách tài khoản"
          columns={columns}
          rowCount={8}
          minWidth={minWidth}
        />
      )
    }
    if (matches.length === 0) {
      return (
        <div className={styles.empty} role="status">
          <h2 className={styles.emptyTitle}>Không có tài khoản nào khớp</h2>
          <p>{noMatchHint(filter)}</p>
        </div>
      )
    }
    return (
      <div>
        <Table
          caption="Danh sách tài khoản"
          columns={columns}
          rows={rows}
          rowKey={({ id }) => id}
          minWidth={minWidth}
        />
        <Pagination
          page={page}
          pageSize={pageSize}
          total={matches.length}
          onPageChange={setPage}
          onPageSizeChange={(size) => {
            setPageSize(size)
            setPage(1)
          }}
        />
      </div>
    )
  }

  return (
    <div className={layout.page}>
      <PageHeader
        title="Tài khoản"
        description="Người đăng nhập CSD và quyền của họ. Vai trò quyết định ai vào được trang nhà phát triển và trang này."
      />
      <div className={layout.filters}>
        <SearchInput
          label="Tìm theo tên hoặc email"
          className={styles.search}
          value={filter.search}
          onChange={(event) => changeFilter({ search: event.target.value })}
        />
        <FilterSelect
          label="Vai trò"
          options={roleOptions}
          value={filter.role}
          onValueChange={(role) => changeFilter({ role: role as RoleFilter })}
        />
        <FilterSelect
          label="Trạng thái"
          options={statusOptions}
          value={filter.status}
          onValueChange={(status) => changeFilter({ status: status as StatusFilter })}
        />
        {filtering && (
          <Button variant="text" onClick={() => changeFilter(noFilter)}>
            Xóa bộ lọc
          </Button>
        )}
      </div>
      {renderList()}
    </div>
  )
}
