import { useEffect, useRef, useState, type ReactNode } from 'react'
import check from '../../assets/developer/check.svg'
import close from '../../assets/developer/close.svg'
import down from '../../assets/developer/down.svg'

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

export function Dropdown({ label, value, options, onChange }: {
  label: string
  value: string
  options: { value: string; label: string }[]
  onChange: (value: string) => void
}) {
  const [open, setOpen] = useState(false)
  return (
    <div className="dev-dropdown"
      // Bấm ra ngoài hoặc Tab đi chỗ khác thì đóng
      onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget)) setOpen(false) }}
      onKeyDown={(e) => { if (e.key === 'Escape') setOpen(false) }}>
      <button type="button" className="dev-pill" aria-expanded={open}
        // Safari không tự focus nút khi bấm, thiếu focus thì không bắt được lúc bấm ra ngoài
        onClick={(e) => { e.currentTarget.focus(); setOpen(!open) }}>
        <span>{label}</span>
        <strong>{options.find((o) => o.value === value)?.label}</strong>
        <img src={down} alt="" />
      </button>
      {open && (
        <ul className="dev-menu">
          {options.map((o) => (
            <li key={o.value}>
              <button type="button" aria-pressed={o.value === value}
                onMouseDown={(e) => e.preventDefault()}
                onClick={() => { onChange(o.value); setOpen(false) }}>
                {o.label}
                {o.value === value && <img src={check} alt="" />}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}

export function Dialog({ title, width, onClose, children }: {
  title: string
  width: number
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
    <dialog ref={ref} className="dev-dialog" style={{ width }} aria-label={title} tabIndex={-1}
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
  const [status, setStatus] = useState('')
  useEffect(() => {
    if (!status) return
    const timer = window.setTimeout(() => setStatus(''), 2000)
    return () => window.clearTimeout(timer)
  }, [status])
  const copy = async () => {
    try {
      await navigator.clipboard.writeText(text)
      setStatus('Đã chép')
    } catch {
      setStatus('Không chép được')
    }
  }
  return (
    <span className="dev-copy">
      <span role="status">{status}</span>
      <button type="button" className="dev-icon" aria-label="Sao chép" onClick={copy}><img src={icon} alt="" /></button>
    </span>
  )
}
