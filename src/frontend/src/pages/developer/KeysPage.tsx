import { useState, type SubmitEvent } from 'react'
import copy from '../../assets/developer/copy-light.svg'
import pencil from '../../assets/developer/pencil.svg'
import trash from '../../assets/developer/trash.svg'
import type { ApiKey } from './fakeData'
import { CopyButton, Dialog, PageHead } from './ui'

// Khóa mẫu cố ý không dùng được, sau này backend sẽ sinh khóa thật
const sampleKey = 'csd-EXAMPLE-KEY-khong-dung-that'

type Modal =
  | { type: 'create' }
  | { type: 'created'; key: string }
  | { type: 'rename'; target: ApiKey }
  | { type: 'revoke'; target: ApiKey }

type Props = {
  keys: ApiKey[]
  onChange: (keys: ApiKey[]) => void
  onDocs: () => void
  onUsage: () => void
}

export default function KeysPage({ keys, onChange, onDocs, onUsage }: Props) {
  const [modal, setModal] = useState<Modal | null>(null)
  const close = () => setModal(null)
  const active = keys.filter((k) => !k.revoked)
  const update = (id: string, patch: Partial<ApiKey>) => onChange(keys.map((k) => (k.id === id ? { ...k, ...patch } : k)))

  const create = (name: string) => {
    const hex = crypto.getRandomValues(new Uint32Array(2))
    const [a, b] = Array.from(hex, (n) => n.toString(16).padStart(8, '0'))
    onChange([...keys, {
      id: `${a}…${b}`,
      name,
      masked: `${sampleKey.slice(0, 8)}•••••${sampleKey.slice(-4)}`,
      createdAt: new Date().toLocaleDateString('sv-SE'), // yyyy-mm-dd
      lastUsedAt: null,
    }])
    setModal({ type: 'created', key: sampleKey })
  }

  return (
    <>
      <PageHead title="API Keys"
        description="Khóa API dùng để xác thực yêu cầu gửi tới hệ thống qua header X-API-Key. Khóa chỉ hiển thị đầy đủ một lần khi tạo. Không chia sẻ khóa hoặc đặt khóa trong mã chạy ở trình duyệt."
        action={<button type="button" className="dev-btn" onClick={onDocs}>Xem tài liệu API</button>} />

      <div className="dev-toolbar">
        <button type="button" className="dev-btn dev-end" onClick={onUsage}>Xem mức dùng</button>
        <button type="button" className="dev-btn primary" onClick={() => setModal({ type: 'create' })}>+ Tạo khóa API mới</button>
      </div>

      <div className="dev-card dev-table dev-keys">
        <table>
          <thead>
            <tr>
              <th>Tên</th>
              <th style={{ width: 180 }}>Mã theo dõi</th>
              <th style={{ width: 190 }}>Khóa</th>
              <th style={{ width: 110 }}>Ngày tạo</th>
              <th style={{ width: 110 }}>Dùng lần cuối</th>
              <th style={{ width: 56 }}><span className="dev-hidden">Thao tác</span></th>
            </tr>
          </thead>
          <tbody>
            {active.map((k) => (
              <tr key={k.id}>
                <td className="dev-name">{k.name}</td>
                <td className="dev-mono">{k.id}</td>
                <td className="dev-mono">{k.masked}</td>
                <td>{k.createdAt}</td>
                <td>{k.lastUsedAt ?? '—'}</td>
                <td>
                  <div className="dev-actions">
                    <button type="button" className="dev-icon" aria-label={`Đổi tên ${k.name}`}
                      onClick={() => setModal({ type: 'rename', target: k })}><img src={pencil} alt="" /></button>
                    <button type="button" className="dev-icon" aria-label={`Thu hồi ${k.name}`}
                      onClick={() => setModal({ type: 'revoke', target: k })}><img src={trash} alt="" /></button>
                  </div>
                </td>
              </tr>
            ))}
            {active.length === 0 && <tr><td colSpan={6} className="dev-empty">Chưa có khóa nào.</td></tr>}
          </tbody>
        </table>
      </div>

      {modal?.type === 'create' && (
        <Dialog title="Tạo khóa API mới" width={420} onClose={close}>
          <p>Đặt tên để dễ nhận biết khóa.</p>
          <NameForm submit="Tạo khóa" onCancel={close} onSubmit={create} />
        </Dialog>
      )}
      {modal?.type === 'created' && (
        <Dialog title="Lưu khóa API của bạn" width={480} onClose={close}>
          <p>Đây là lần duy nhất khóa được hiển thị đầy đủ. Hãy sao chép và lưu ở nơi an toàn, ví dụ biến môi trường trên máy chủ.</p>
          <div className="dev-newkey">
            <span className="dev-mono">{modal.key}</span>
            <CopyButton text={modal.key} icon={copy} />
          </div>
          <div className="dev-dialog-actions">
            <button type="button" className="dev-btn primary" onClick={close}>Tôi đã lưu khóa</button>
          </div>
        </Dialog>
      )}
      {modal?.type === 'rename' && (
        <Dialog title="Đổi tên khóa API" width={380} onClose={close}>
          <NameForm submit="Lưu" initial={modal.target.name} onCancel={close}
            onSubmit={(name) => { update(modal.target.id, { name }); close() }} />
        </Dialog>
      )}
      {modal?.type === 'revoke' && (
        <Dialog title="Thu hồi khóa API" width={400} onClose={close}>
          <p className="dev-strong">
            Khóa "{modal.target.name}" sẽ bị vô hiệu ngay. Mọi yêu cầu dùng khóa này bị từ chối, hệ thống đang phụ thuộc
            vào nó có thể ngừng hoạt động. Không thể khôi phục.
          </p>
          <div className="dev-dialog-actions">
            <button type="button" className="dev-btn" onClick={close}>Hủy</button>
            <button type="button" className="dev-btn danger"
              onClick={() => { update(modal.target.id, { revoked: true }); close() }}>Thu hồi</button>
          </div>
        </Dialog>
      )}
    </>
  )
}

function NameForm({ initial = '', submit, onSubmit, onCancel }: {
  initial?: string
  submit: string
  onSubmit: (name: string) => void
  onCancel: () => void
}) {
  const [name, setName] = useState(initial)
  const send = (e: SubmitEvent) => {
    e.preventDefault()
    if (name.trim()) onSubmit(name.trim())
  }
  return (
    <form onSubmit={send}>
      <label>
        Tên khóa
        <input value={name} onChange={(e) => setName(e.target.value)} maxLength={60} required />
      </label>
      <div className="dev-dialog-actions">
        <button type="button" className="dev-btn" onClick={onCancel}>Hủy</button>
        <button type="submit" className="dev-btn primary" disabled={!name.trim()}>{submit}</button>
      </div>
    </form>
  )
}
