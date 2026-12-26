import { useEffect, useRef, useState, useSyncExternalStore, type CSSProperties, type ReactNode } from 'react'
import check from '../../assets/developer/check.svg'
import close from '../../assets/developer/close.svg'
import down from '../../assets/developer/down.svg'
import type { Range } from './portalApi'
import { dismissToast, getToasts, onToasts, toast } from './toast'
import { matches } from './usageView'

export function PageHead({ title, description, action }: { title: string; description: string; action?: ReactNode }) {
  return (
    <div className="dev-head">
      <div>
        <h1>{title}</h1>
        <p>{description}</p>
      </div>
      {action}
    </div>
  )
}

export const Method = ({ name }: { name: string }) => <span className="dev-method" data-method={name}>{name}</span>

// Nhóm nút chọn một, nền chọn trượt theo lựa chọn
export function Switch<T extends string>({ label, value, options, onChange }: {
  label: string
  value: T
  options: { value: T; label: string }[]
  onChange: (value: T) => void
}) {
  const style = { '--count': options.length, '--active': options.findIndex((o) => o.value === value) } as CSSProperties
  return (
    <div className="dev-switch" role="group" aria-label={label} style={style}>
      {options.map((o) => (
        <button key={o.value} type="button" aria-pressed={o.value === value} onClick={() => onChange(o.value)}>{o.label}</button>
      ))}
    </div>
  )
}

export const RangeSwitch = ({ value, onChange }: { value: Range; onChange: (value: Range) => void }) => (
  <Switch label="Thời gian" value={value} onChange={onChange}
    options={[{ value: 'today', label: 'Hôm nay' }, { value: '7d', label: '7 ngày' }, { value: '30d', label: '30 ngày' }]} />
)

export function Dropdown({ label, value, options, onChange }: {
  label: string
  value: string
  options: { value: string; label: string }[]
  onChange: (value: string) => void
}) {
  const [open, setOpen] = useState(false)
  // Danh sách dài thì có ô gõ để tìm
  const [search, setSearch] = useState('')
  const input = useRef<HTMLInputElement>(null)
  const shown = options.filter((o) => matches(o.label, search))
  useEffect(() => { if (open) input.current?.focus() }, [open])
  const pick = (next: string) => { onChange(next); setOpen(false) }
  return (
    <div className="dev-dropdown"
      // Bấm ra ngoài hoặc Tab đi chỗ khác thì đóng
      onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) setOpen(false) }}
      onKeyDown={(e) => { if (e.key === 'Escape') setOpen(false) }}>
      <button type="button" className="dev-pill" aria-expanded={open}
        // Safari không tự focus nút khi bấm, thiếu focus thì không bắt được lúc bấm ra ngoài
        onClick={(e) => { e.currentTarget.focus(); setSearch(''); setOpen(!open) }}>
        <span>{label}</span>
        <strong>{options.find((o) => o.value === value)?.label}</strong>
        <img src={down} alt="" />
      </button>
      {/* Luôn có sẵn, CSS ẩn/hiện để lúc đóng cũng có hiệu ứng */}
      <ul className="dev-menu" data-open={open || undefined}>
        {options.length > 8 && (
          <li className="dev-menu-search">
            <input ref={input} type="search" value={search} placeholder="Tìm theo tên" aria-label={`Tìm ${label.toLowerCase()}`}
              onChange={(e) => setSearch(e.target.value)}
              onKeyDown={(e) => { if (e.key === 'Enter' && search.trim() && shown[0]) pick(shown[0].value) }} />
          </li>
        )}
        {shown.length === 0 && <li className="dev-menu-none">Không tìm thấy</li>}
        {shown.map((o) => (
          <li key={o.value}>
            <button type="button" aria-pressed={o.value === value}
              onMouseDown={(e) => e.preventDefault()}
              onClick={() => pick(o.value)}>
              {o.label}
              {o.value === value && <img src={check} alt="" />}
            </button>
          </li>
        ))}
      </ul>
    </div>
  )
}

export function Dialog({ title, width, closing, onClose, children }: {
  title: string
  width: number
  closing: boolean     // đang chạy hiệu ứng đóng
  onClose: () => void
  children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current!
    dialog.showModal()
    // Có ô nhập thì đưa con trỏ vào đó; không thì giữ ở hộp thoại để Enter không lỡ tay đóng mất khóa vừa tạo
    ;(dialog.querySelector('input') ?? dialog).focus()
    return () => dialog.close()
  }, [])
  return (
    <dialog ref={ref} className="dev-dialog" data-leaving={closing || undefined} style={{ width }} aria-label={title} tabIndex={-1}
      onCancel={(e) => { e.preventDefault(); onClose() }}>
      <div className="dev-dialog-head">
        <h2>{title}</h2>
        <button type="button" className="dev-icon" aria-label="Đóng" onClick={onClose}><img src={close} alt="" /></button>
      </div>
      {children}
    </dialog>
  )
}

export function CopyButton({ text, icon }: { text: string; icon: string }) {
  const [copied, setCopied] = useState(false)
  useEffect(() => {
    if (!copied) return
    const timer = window.setTimeout(() => setCopied(false), 2000)
    return () => window.clearTimeout(timer)
  }, [copied])
  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text)
      setCopied(true)
      toast('Đã sao chép')
    } catch {
      toast('Không sao chép được', 'error')
    }
  }
  return (
    <button type="button" className="dev-icon dev-copy" aria-label="Sao chép" onClick={copy}><img key={String(copied)} src={copied ? check : icon} alt="" /></button>
  )
}

export function Toaster() {
  const toasts = useSyncExternalStore(onToasts, getToasts)
  const ref = useRef<HTMLDivElement>(null)
  const newest = toasts.at(-1)?.id
  // Có thông báo mới khi hộp thoại đang mở thì mở lại popover để nằm trên hộp thoại
  useEffect(() => {
    const el = ref.current!
    const open = el.matches(':popover-open')
    if (open && (newest === undefined || document.querySelector('dialog[open]'))) el.hidePopover()
    if (newest !== undefined && !el.matches(':popover-open')) el.showPopover()
  }, [newest])
  return (
    <div ref={ref} popover="manual" className="dev-toasts" role="status">
      {toasts.map((t) => (
        <div key={t.id} className="dev-toast" data-kind={t.kind} data-leaving={t.leaving}>
          <span>{t.text}</span>
          <button type="button" className="dev-icon" aria-label="Đóng thông báo" onClick={() => dismissToast(t.id)}><img src={close} alt="" /></button>
        </div>
      ))}
    </div>
  )
}
