import { useEffect, useState, type SubmitEvent } from 'react'
import copy from '../../assets/developer/copy-light.svg'
import pencil from '../../assets/developer/pencil.svg'
import trash from '../../assets/developer/trash.svg'
import { createKey, listKeys, listProjects, renameKey, revokeKey, type ApiKey } from './portalApi'
import { formatDate, matches, shortId } from './usageView'
import { toast } from './toast'
import { CopyButton, Dialog, PageHead } from './ui'

// Khóa tạo ở đây thuộc dự án này; giao diện chưa có chỗ chọn dự án
const projectName = 'Nhóm 1.2'
// Số khóa hiện lúc đầu và thêm sau mỗi lần bấm "Xem thêm"
const pageSize = 10
// Khớp MaxActiveKeys trong PortalController.cs; máy chủ là nơi chặn thật
const maxActiveKeys = 10

type Modal =
  | { type: 'create' }
  | { type: 'created'; key: string }
  | { type: 'rename'; target: ApiKey }
  | { type: 'revoke'; target: ApiKey }

export default function KeysPage() {
  const [keys, setKeys] = useState<ApiKey[] | null>(null)
  const [failed, setFailed] = useState(false)
  const [search, setSearch] = useState('')
  const [limit, setLimit] = useState(pageSize)
  const found = keys?.filter((k) => matches(k.name, search)) ?? []
  const active = keys?.filter((k) => k.project.name === projectName).length ?? 0
  const full = active >= maxActiveKeys
  const [modal, setModal] = useState<Modal | null>(null)
  const [busy, setBusy] = useState(false)
  const [closing, setClosing] = useState(false)
  // Chờ hiệu ứng đóng (khớp dev-leave trong developer.css) rồi mới bỏ hộp thoại
  const close = () => {
    if (closing) return
    setClosing(true)
    window.setTimeout(() => { setModal(null); setClosing(false) }, 200)
  }

  const load = () => listKeys().then((ks) => { setKeys(ks); setFailed(false) }, (e: Error) => { setFailed(true); toast(e.message, 'error') })
  useEffect(() => { load() }, [])

  // Gọi máy chủ; lỗi thì hiện thông báo và giữ hộp thoại để thử lại
  const run = async (action: () => Promise<Modal | null>, done?: string) => {
    setBusy(true)
    try {
      const next = await action()
      if (next) setModal(next)
      else close()
      if (done) toast(done)
      await load()
    } catch (e) {
      toast((e as Error).message, 'error')
    } finally {
      setBusy(false)
    }
  }

  const create = (name: string) => run(async () => {
    const projects = await listProjects()
    const project = projects.find((p) => p.name === projectName) ?? projects[0]
    if (!project) throw new Error('Chưa có dự án nào để gắn khóa.')
    const created = await createKey(name, project.id)
    return { type: 'created', key: created.secret }
  })

  return (
    <>
      <PageHead title="Khóa API"
        description="Khóa dùng để xác thực yêu cầu qua header X-API-Key và chỉ hiển thị đầy đủ một lần khi tạo. Không chia sẻ khóa hoặc đặt khóa trong mã chạy ở trình duyệt."
        action={<button type="button" className="dev-btn primary" disabled={full} title={full ? 'Thu hồi bớt khóa để tạo khóa mới' : undefined}
          onClick={() => setModal({ type: 'create' })}>Tạo khóa mới</button>} />

      {!!keys?.length && (
        <div className="dev-toolbar">
          <input type="search" className="dev-search" value={search} placeholder="Tìm khóa theo tên" aria-label="Tìm khóa theo tên"
            onChange={(e) => { setSearch(e.target.value); setLimit(pageSize) }} />
          <span className="dev-count">
            {search.trim() ? `Tìm thấy ${found.length} khóa` : `Đang dùng ${active}/${maxActiveKeys} khóa${full ? '. Thu hồi bớt khóa để tạo khóa mới.' : ''}`}
          </span>
        </div>
      )}
      <div className="dev-card dev-table dev-keys">
        <table>
          <thead>
            <tr>
              <th>Tên</th>
              <th style={{ width: '24%' }}>Khóa</th>
              <th style={{ width: '16%' }}>Ngày tạo</th>
              <th style={{ width: '16%' }}>Dùng lần cuối</th>
              <th style={{ width: 88 }}><span className="dev-hidden">Thao tác</span></th>
            </tr>
          </thead>
          <tbody>
            {found.slice(0, limit).map((k) => (
              <tr key={k.id}>
                <td className="dev-name">{k.name}<small className="dev-mono" title="Mã theo dõi">{shortId(k.public_id)}</small></td>
                <td className="dev-mono" data-label="Khóa">{k.masked_key}</td>
                <td data-label="Ngày tạo">{formatDate(k.created_at)}</td>
                <td data-label="Dùng lần cuối">{formatDate(k.last_used_at)}</td>
                <td>
                  <div className="dev-actions">
                    <button type="button" className="dev-icon" aria-label={`Đổi tên ${k.name}`}
                      onClick={() => setModal({ type: 'rename', target: k })}><img src={pencil} alt="" /></button>
                    <button type="button" className="dev-icon dev-icon-danger" aria-label={`Thu hồi ${k.name}`}
                      onClick={() => setModal({ type: 'revoke', target: k })}><img src={trash} alt="" /></button>
                  </div>
                </td>
              </tr>
            ))}
            {!keys && <tr><td colSpan={5} className="dev-empty">{failed ? 'Không tải được danh sách khóa.' : 'Đang tải…'}</td></tr>}
            {keys?.length === 0 && <tr><td colSpan={5} className="dev-empty">Chưa có khóa nào.</td></tr>}
            {!!keys?.length && !found.length && <tr><td colSpan={5} className="dev-empty">Không có khóa nào khớp "{search.trim()}".</td></tr>}
          </tbody>
        </table>
        {found.length > limit && (
          <button type="button" className="dev-more" onClick={() => setLimit(limit + pageSize)}>Xem thêm ({found.length - limit} khóa)</button>
        )}
      </div>

      {modal?.type === 'create' && (
        <Dialog title="Tạo khóa API mới" width={420} closing={closing} onClose={close}>
          <p>Đặt tên để dễ nhận biết khóa.</p>
          <NameForm submit="Tạo khóa" busy={busy} onCancel={close} onSubmit={create} />
        </Dialog>
      )}
      {modal?.type === 'created' && (
        <Dialog title="Lưu khóa API của bạn" width={480} closing={closing} onClose={close}>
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
        <Dialog title="Đổi tên khóa API" width={380} closing={closing} onClose={close}>
          <NameForm submit="Lưu" initial={modal.target.name} busy={busy} onCancel={close}
            onSubmit={(name) => run(async () => { await renameKey(modal.target.id, name); return null }, 'Đã đổi tên khóa')} />
        </Dialog>
      )}
      {modal?.type === 'revoke' && (
        <Dialog title="Thu hồi khóa API" width={400} closing={closing} onClose={close}>
          <p className="dev-strong">
            Khóa "{modal.target.name}" sẽ bị vô hiệu ngay. Mọi yêu cầu dùng khóa này bị từ chối, hệ thống đang phụ thuộc
            vào nó có thể ngừng hoạt động. Không thể khôi phục.
          </p>
          <div className="dev-dialog-actions">
            <button type="button" className="dev-btn" onClick={close}>Hủy</button>
            <button type="button" className="dev-btn danger" disabled={busy}
              onClick={() => run(async () => { await revokeKey(modal.target.id); return null }, 'Đã thu hồi khóa')}>Thu hồi</button>
          </div>
        </Dialog>
      )}
    </>
  )
}

function NameForm({ initial = '', submit, busy, onSubmit, onCancel }: {
  initial?: string
  submit: string
  busy: boolean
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
        <button type="submit" className="dev-btn primary" disabled={!name.trim() || busy}>{submit}</button>
      </div>
    </form>
  )
}
