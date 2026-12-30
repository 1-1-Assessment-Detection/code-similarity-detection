import { useState } from 'react'
import { Navigate, useParams } from 'react-router'
import { DetailHeader } from '../../components/blocks/DetailHeader'
import { Section } from '../../components/blocks/Section'
import { Button } from '../../components/ui/Button'
import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { RadioList } from '../../components/ui/RadioList'
import { Table, type Column } from '../../components/ui/Table'
import { formatDate, formatDateTime, formatNumber } from '../../lib/format'
import { links } from '../../lib/links'
import { useToast } from '../../lib/toast'
import {
  accountStatus,
  roleLabels,
  signInLabels,
  type Account,
  type AccountKey,
  type Role,
} from '../../lib/types'
import { useAdminData } from '../../mocks/data'
import layout from '../AdminLayout.module.css'
import styles from './AccountPage.module.css'

const roleOptions: { value: Role; label: string; description: string }[] = [
  {
    value: 'user',
    label: roleLabels.user,
    description: 'Quét bài và xem báo cáo của mình.',
  },
  {
    value: 'developer',
    label: roleLabels.developer,
    description:
      'Thêm trang nhà phát triển: tạo khóa API và xem mức dùng. Phải đăng nhập bằng Google.',
  },
  {
    value: 'admin',
    label: roleLabels.admin,
    description: 'Thêm trang này: quản lý tài khoản, service và máy chủ.',
  },
]

// Một biến duy nhất nên không bao giờ có hai hộp thoại chồng lên nhau.
type OpenDialog = { type: 'grant-admin' } | { type: 'suspend' } | { type: 'revoke'; key: AccountKey }

export function AccountPage() {
  const { id } = useParams()
  const account = useAdminData().accounts.find((other) => other.id === id)
  if (!account) return <Navigate to={links.accounts} replace />
  // Đổi tài khoản thì dựng lại từ đầu, để vai trò đang chọn dở không dính sang người khác.
  return <AccountDetail key={account.id} account={account} />
}

function AccountDetail({ account }: { account: Account }) {
  const { setRole, setSuspended, revokeKey } = useAdminData()
  const showToast = useToast()
  const [selectedRole, setSelectedRole] = useState(account.role)
  const [dialog, setDialog] = useState<OpenDialog>()
  const close = () => setDialog(undefined)
  const { name, suspended, keys } = account

  function saveRole() {
    setRole(account.id, selectedRole)
    showToast(`Đã lưu vai trò của ${name}.`)
  }

  const info = [
    { label: 'Đăng nhập bằng', value: signInLabels[account.signIn] },
    { label: 'Ngày tạo', value: formatDate(account.createdAt) },
    { label: 'Lượt quét', value: formatNumber(account.scanCount) },
    {
      label: 'Lượt quét gần nhất',
      value: account.lastScanAt ? formatDateTime(account.lastScanAt) : 'Chưa có',
    },
  ]

  return (
    <div className={layout.page}>
      <DetailHeader
        parent={{ to: links.accounts, label: 'Tài khoản' }}
        name={name}
        status={accountStatus(account)}
        description={account.email}
        actions={
          suspended ? (
            <Button
              variant="secondary"
              icon="circle-check"
              onClick={() => {
                setSuspended(account.id, false)
                showToast(`Đã mở lại tài khoản ${name}.`)
              }}
            >
              Mở lại tài khoản
            </Button>
          ) : (
            <Button variant="secondary" icon="pause" onClick={() => setDialog({ type: 'suspend' })}>
              Tạm ngưng tài khoản
            </Button>
          )
        }
      />

      <div className={styles.columns}>
        <Section title="Vai trò">
          <RadioList
            label="Vai trò"
            options={roleOptions}
            value={selectedRole}
            onValueChange={setSelectedRole}
          />
          <Button
            className={styles.save}
            disabled={selectedRole === account.role}
            onClick={() =>
              selectedRole === 'admin' ? setDialog({ type: 'grant-admin' }) : saveRole()
            }
          >
            Lưu vai trò
          </Button>
        </Section>
        <div className={styles.info}>
          <Section title="Thông tin">
            <dl className={styles.infoList}>
              {info.map(({ label, value }) => (
                <div key={label} className={styles.infoRow}>
                  <dt>{label}</dt>
                  <dd>{value}</dd>
                </div>
              ))}
            </dl>
          </Section>
        </div>
      </div>

      <Section title="Khóa API của tài khoản này">
        {keys.length > 0 ? (
          <Table
            caption={`Khóa API của ${name}`}
            columns={keyColumns((key) => setDialog({ type: 'revoke', key }))}
            rows={keys}
            rowKey={(key) => key.id}
            minWidth={800}
          />
        ) : (
          <p className={layout.note}>Tài khoản này chưa có khóa nào.</p>
        )}
      </Section>

      {dialog?.type === 'grant-admin' && (
        <ConfirmDialog
          icon="users"
          title={`Cho ${name} quyền quản trị?`}
          description="Người này sẽ xem được mọi tài khoản, khởi động lại service và đọc log máy chủ. Thay đổi có hiệu lực ngay."
          confirmLabel="Cấp quyền quản trị"
          onConfirm={saveRole}
          onClose={close}
        />
      )}
      {dialog?.type === 'suspend' && (
        <ConfirmDialog
          icon="pause"
          title="Tạm ngưng tài khoản này?"
          description={[
            `${name} sẽ bị đăng xuất và không đăng nhập lại được.`,
            keys.length > 0 && `${keys.length} khóa API của tài khoản cũng bị từ chối.`,
            'Lượt quét vẫn được giữ và có thể mở lại tài khoản bất cứ lúc nào.',
          ]
            .filter(Boolean)
            .join(' ')}
          confirmLabel="Tạm ngưng"
          danger
          onConfirm={() => {
            setSuspended(account.id, true)
            showToast(`Đã tạm ngưng tài khoản ${name}.`)
          }}
          onClose={close}
        />
      )}
      {dialog?.type === 'revoke' && (
        <ConfirmDialog
          icon="key-round"
          title={`Thu hồi khóa ${dialog.key.name}?`}
          description="Khóa ngừng hoạt động ngay và không khôi phục được. Hệ thống nào còn dùng khóa này sẽ bị từ chối mọi yêu cầu."
          confirmLabel="Thu hồi khóa"
          danger
          onConfirm={() => {
            revokeKey(account.id, dialog.key.id)
            showToast(`Đã thu hồi khóa ${dialog.key.name}.`)
          }}
          onClose={close}
        />
      )}
    </div>
  )
}

const keyColumns = (onRevoke: (key: AccountKey) => void): Column<AccountKey>[] => [
  {
    key: 'name',
    header: 'Tên',
    bone: '60%',
    cell: ({ name }) => <span className={styles.keyName}>{name}</span>,
  },
  {
    key: 'maskedKey',
    header: 'Khóa',
    width: 170,
    bone: '70%',
    cell: ({ maskedKey }) => <code className={styles.key}>{maskedKey}</code>,
  },
  {
    key: 'createdAt',
    header: 'Ngày tạo',
    width: 100,
    bone: '65%',
    cell: ({ createdAt }) => formatDate(createdAt),
  },
  {
    key: 'lastUsedAt',
    header: 'Dùng lần cuối',
    width: 110,
    bone: '65%',
    cell: ({ lastUsedAt }) => (lastUsedAt ? formatDate(lastUsedAt) : 'Chưa dùng'),
  },
  {
    key: 'actions',
    header: 'Thao tác',
    width: 72,
    bone: '65%',
    cell: (key) => (
      <button
        type="button"
        className={styles.revoke}
        aria-label={`Thu hồi khóa ${key.name}`}
        onClick={() => onRevoke(key)}
      >
        Thu hồi
      </button>
    ),
  },
]
