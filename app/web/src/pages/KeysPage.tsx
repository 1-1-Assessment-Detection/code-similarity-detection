import { useCallback, useEffect, useRef, useState } from 'react'
import { go } from '../route.ts'
import { createKey, listKeys, listProjects, renameKey, revokeKey, type ApiKey, type CreatedKey, type Project } from '../api.ts'
import { FilterSelect } from '../components/FilterSelect.tsx'
import { CopyIcon, DownIcon, PencilIcon, TrashIcon } from '../components/Icons.tsx'
import { Modal } from '../components/Modal.tsx'
import { formatDate, shortId } from '../format.ts'

type Dialog =
  | { kind: 'create' }
  | { kind: 'created'; created: CreatedKey }
  | { kind: 'rename'; key: ApiKey }
  | { kind: 'revoke'; key: ApiKey }

// Figma 02, 04–08
export function KeysPage() {
  const [projects, setProjects] = useState<Project[]>([])
  const [projectId, setProjectId] = useState<string | null>(null)
  const [keys, setKeys] = useState<ApiKey[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [dialog, setDialog] = useState<Dialog | null>(null)

  // Chỉ nhận kết quả của lần tải mới nhất: đổi dự án nhanh thì kết quả cũ về muộn không đè bảng
  const latest = useRef(0)
  const reload = useCallback(() => {
    const id = ++latest.current
    listKeys(projectId ?? undefined).then(
      ks => { if (id === latest.current) { setKeys(ks); setError(null) } },
      e => { if (id === latest.current) setError(e.message) })
  }, [projectId])
  const pickProject = (id: string | null) => { setProjectId(id); setKeys(null) }

  useEffect(() => { listProjects().then(setProjects, e => setError(e.message)) }, [])
  useEffect(reload, [reload])

  const close = useCallback(() => setDialog(null), [])

  return (
    <>
      <header className="page-head">
        <div>
          <h1>API Keys</h1>
          <p className="lead">
            Khóa API dùng để xác thực yêu cầu gửi tới hệ thống qua header X-API-Key. Khóa chỉ hiển thị đầy đủ một lần khi tạo.
            Không chia sẻ khóa hoặc đặt khóa trong mã chạy ở trình duyệt.
          </p>
        </div>
        <button className="btn" onClick={() => go('docs')}>Xem tài liệu API</button>
      </header>

      <div className="toolbar">
        <FilterSelect label="Dự án" options={projects} value={projectId} onChange={pickProject} search="Tìm dự án" />
        <span className="grow" />
        <button className="btn" onClick={() => go('usage', projectId ? { project: projectId } : undefined)}>Xem mức dùng</button>
        <button className="btn primary" onClick={() => setDialog({ kind: 'create' })}>+ Tạo khóa API mới</button>
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr><th>Tên</th><th>Mã theo dõi</th><th>Khóa</th><th>Dự án</th><th>Ngày tạo</th><th>Dùng lần cuối</th><th /></tr>
          </thead>
          <tbody>
            {keys?.map(k => (
              <tr key={k.id}>
                <td className="strong">{k.name}</td>
                <td className="mono">{shortId(k.public_id)}</td>
                <td className="mono">{k.masked_key}</td>
                <td>{k.project.name}</td>
                <td>{formatDate(k.created_at)}</td>
                <td>{formatDate(k.last_used_at)}</td>
                <td className="actions">
                  <button className="icon-btn" aria-label={`Đổi tên ${k.name}`} onClick={() => setDialog({ kind: 'rename', key: k })}><PencilIcon /></button>
                  <button className="icon-btn" aria-label={`Thu hồi ${k.name}`} onClick={() => setDialog({ kind: 'revoke', key: k })}><TrashIcon /></button>
                </td>
              </tr>
            ))}
            {keys?.length === 0 && (
              <tr><td colSpan={7} className="empty">Chưa có khóa nào. Bấm “+ Tạo khóa API mới” để tạo khóa đầu tiên.</td></tr>
            )}
            {keys === null && !error && <tr><td colSpan={7} className="empty">Đang tải…</td></tr>}
          </tbody>
        </table>
      </div>

      {dialog?.kind === 'create' && (
        <CreateDialog projects={projects} onClose={close}
          onCreated={created => { setDialog({ kind: 'created', created }); reload() }} />
      )}
      {dialog?.kind === 'created' && <CreatedDialog secret={dialog.created.secret} onClose={close} />}
      {dialog?.kind === 'rename' && (
        <RenameDialog apiKey={dialog.key} onClose={close} onDone={() => { close(); reload() }} />
      )}
      {dialog?.kind === 'revoke' && (
        <RevokeDialog apiKey={dialog.key} onClose={close} onDone={() => { close(); reload() }} />
      )}
    </>
  )
}

// Gửi một lần: nút bị khóa khi đang gửi, nên bấm liên tiếp không tạo trùng
function useSubmit() {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const run = async (action: () => Promise<void>) => {
    if (busy) return
    setBusy(true)
    setError(null)
    try { await action() } catch (e) { setError((e as Error).message) } finally { setBusy(false) }
  }
  return { busy, error, run }
}

function CreateDialog({ projects, onClose, onCreated }: {
  projects: Project[]; onClose: () => void; onCreated: (c: CreatedKey) => void
}) {
  const [name, setName] = useState('')
  const [picked, setProjectId] = useState('')
  const projectId = picked || ((projects.find(p => p.name === 'Nhóm 1.2') ?? projects[0])?.id ?? '')
  const { busy, error, run } = useSubmit()
  const submit = () => run(async () => onCreated(await createKey(name, projectId)))
  // Đang tạo thì không cho đóng: đóng rồi mở lại sẽ tạo thêm khóa và làm mất khóa đầy đủ của lần trước
  const closeIfIdle = useCallback(() => { if (!busy) onClose() }, [busy, onClose])

  return (
    <Modal title="Tạo khóa API mới" width={420} onClose={closeIfIdle}>
      <p className="muted">Đặt tên và chọn dự án để dễ nhận biết khóa.</p>
      <form className="dialog-body" onSubmit={e => { e.preventDefault(); submit() }}>
        <label className="field">
          <span>Tên khóa</span>
          <input autoFocus maxLength={100} placeholder="ví dụ nhom-1.2-staging" value={name} onChange={e => setName(e.target.value)} />
        </label>
        <label className="field">
          <span>Dự án</span>
          <span className="select">
            <select value={projectId} onChange={e => setProjectId(e.target.value)}>
              {projects.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
            <DownIcon size={16} />
          </span>
        </label>
        {error && <p className="error" role="alert">{error}</p>}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose} disabled={busy}>Hủy</button>
          <button type="submit" className="btn primary" disabled={busy || !name.trim() || !projectId}>{busy ? 'Đang tạo…' : 'Tạo khóa'}</button>
        </div>
      </form>
    </Modal>
  )
}

function CreatedDialog({ secret, onClose }: { secret: string; onClose: () => void }) {
  const [copied, setCopied] = useState(false)
  const copy = () => navigator.clipboard.writeText(secret).then(() => setCopied(true), () => setCopied(false))

  return (
    <Modal title="Lưu khóa API của bạn" width={480} onClose={onClose}>
      <p className="muted">
        Đây là lần duy nhất khóa được hiển thị đầy đủ. Hãy sao chép và lưu ở nơi an toàn, ví dụ biến môi trường trên máy chủ.
      </p>
      <div className="secret">
        <code>{secret}</code>
        <button className="icon-btn" aria-label="Sao chép khóa" onClick={copy}><CopyIcon /></button>
      </div>
      {copied && <p className="ok" role="status">Đã sao chép khóa.</p>}
      <div className="dialog-actions">
        <button className="btn primary" onClick={onClose}>Tôi đã lưu khóa</button>
      </div>
    </Modal>
  )
}

function RenameDialog({ apiKey, onClose, onDone }: { apiKey: ApiKey; onClose: () => void; onDone: () => void }) {
  const [name, setName] = useState(apiKey.name)
  const { busy, error, run } = useSubmit()

  return (
    <Modal title="Đổi tên khóa API" width={380} onClose={onClose}>
      <form className="dialog-body" onSubmit={e => { e.preventDefault(); run(async () => { await renameKey(apiKey.id, name); onDone() }) }}>
        <label className="field">
          <span>Tên khóa</span>
          <input autoFocus maxLength={100} value={name} onChange={e => setName(e.target.value)} />
        </label>
        {error && <p className="error" role="alert">{error}</p>}
        <div className="dialog-actions">
          <button type="button" className="btn" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn primary" disabled={busy || !name.trim()}>Lưu</button>
        </div>
      </form>
    </Modal>
  )
}

function RevokeDialog({ apiKey, onClose, onDone }: { apiKey: ApiKey; onClose: () => void; onDone: () => void }) {
  const { busy, error, run } = useSubmit()

  return (
    <Modal title="Thu hồi khóa API" width={400} onClose={onClose}>
      <p className="body">
        Khóa "{apiKey.name}" sẽ bị vô hiệu ngay. Mọi yêu cầu dùng khóa này bị từ chối, hệ thống đang phụ thuộc vào nó có thể ngừng
        hoạt động. Không thể khôi phục.
      </p>
      {error && <p className="error" role="alert">{error}</p>}
      <div className="dialog-actions">
        <button className="btn" onClick={onClose}>Hủy</button>
        <button className="btn danger" disabled={busy} onClick={() => run(async () => { await revokeKey(apiKey.id); onDone() })}>Thu hồi</button>
      </div>
    </Modal>
  )
}
