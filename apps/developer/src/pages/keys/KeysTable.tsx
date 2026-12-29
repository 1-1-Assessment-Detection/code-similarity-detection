import { IconButton } from '../../components/ui/IconButton'
import { Table, type Column } from '../../components/ui/Table'
import { formatDate, shortId } from '../../lib/format'
import type { ApiKey } from '../../lib/keys'
import styles from './KeysTable.module.css'

type KeysTableProps = {
  keys: ApiKey[]
  onRename: (key: ApiKey) => void
  onRevoke: (key: ApiKey) => void
}

const layout = [
  { key: 'name', header: 'Tên' },
  { key: 'public_id', header: 'Mã theo dõi', width: 170 },
  { key: 'masked_key', header: 'Khóa', width: 190 },
  { key: 'created_at', header: 'Ngày tạo', width: 100 },
  { key: 'last_used_at', header: 'Dùng lần cuối', width: 110 },
  { key: 'actions', header: 'Thao tác', width: 76 },
] as const

type ColumnKey = (typeof layout)[number]['key']

const table = { rowKey: (key: { id: string }) => key.id, minWidth: 920 }

export function KeysTable({ keys, onRename, onRevoke }: KeysTableProps) {
  const cells: Record<ColumnKey, Column<ApiKey>['cell']> = {
    name: (key) => <span className={styles.name}>{key.name}</span>,
    public_id: (key) => <code className={styles.code}>{shortId(key.public_id)}</code>,
    masked_key: (key) => <code className={styles.code}>{key.masked_key}</code>,
    created_at: (key) => formatDate(key.created_at),
    last_used_at: (key) => (key.last_used_at ? formatDate(key.last_used_at) : 'Chưa dùng'),
    actions: (key) => (
      <div className={styles.actions}>
        <IconButton
          icon="pencil"
          label={`Đổi tên khóa ${key.name}`}
          outlined
          onClick={() => onRename(key)}
        />
        <IconButton
          icon="trash-2"
          label={`Thu hồi khóa ${key.name}`}
          outlined
          onClick={() => onRevoke(key)}
        />
      </div>
    ),
  }

  return (
    <Table
      caption="Danh sách khóa API"
      columns={layout.map((column) => ({ ...column, cell: cells[column.key] }))}
      rows={keys}
      {...table}
    />
  )
}

// Độ dài từng thanh xám theo thiết kế, tính theo bề rộng cột.
const boneWidths: Record<ColumnKey, string> = {
  name: '60%',
  public_id: '45%',
  masked_key: '70%',
  created_at: '50%',
  last_used_at: '55%',
  actions: '65%',
}

/** Bảng khóa lúc đang tải. */
export function KeysSkeleton() {
  return (
    <div aria-busy>
      <Table
        caption="Đang tải danh sách khóa"
        columns={layout.map((column) => ({
          ...column,
          cell: () => (
            <div className={styles.bone}>
              <span style={{ width: boneWidths[column.key] }} />
            </div>
          ),
        }))}
        rows={[{ id: '1' }, { id: '2' }, { id: '3' }]}
        {...table}
      />
    </div>
  )
}
