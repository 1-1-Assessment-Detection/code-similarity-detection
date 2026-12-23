import { useEffect, useRef, useState } from 'react'
import { CheckIcon, DownIcon, SearchIcon, UpIcon } from './Icons.tsx'

export interface Option { id: string; name: string }

// Nút lọc dạng viên thuốc "Nhãn  Giá trị ▾", mở danh sách có ô tìm (Figma 04)
export function FilterSelect({ label, options, value, onChange, allLabel = 'Tất cả', search }: {
  label: string
  options: Option[]
  value: string | null              // null = tất cả
  onChange: (id: string | null) => void
  allLabel?: string | null           // null = không có lựa chọn "Tất cả"
  search?: string                    // placeholder ô tìm; bỏ trống = không có ô tìm
}) {
  const [open, setOpen] = useState(false)
  const [query, setQuery] = useState('')
  const box = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return
    const onDown = (e: MouseEvent) => { if (!box.current?.contains(e.target as Node)) setOpen(false) }
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false) }
    document.addEventListener('mousedown', onDown)
    document.addEventListener('keydown', onKey)
    return () => { document.removeEventListener('mousedown', onDown); document.removeEventListener('keydown', onKey) }
  }, [open])

  const current = options.find(o => o.id === value)?.name ?? allLabel ?? ''
  const shown = options.filter(o => o.name.toLowerCase().includes(query.trim().toLowerCase()))
  const pick = (id: string | null) => { onChange(id); setOpen(false); setQuery('') }

  return (
    <div className="filter" ref={box}>
      <button className={'pill' + (open ? ' open' : '')} aria-haspopup="listbox" aria-expanded={open} onClick={() => setOpen(!open)}>
        <span className="pill-label">{label}</span>
        <span className="pill-value">{current}</span>
        {open ? <UpIcon size={14} /> : <DownIcon size={14} />}
      </button>
      {open && (
        <div className="menu" role="listbox" aria-label={label}>
          {search && (
            <>
              <label className="menu-search">
                <SearchIcon size={16} />
                <input autoFocus placeholder={search} value={query} onChange={e => setQuery(e.target.value)} />
              </label>
              <div className="divider" />
            </>
          )}
          {allLabel !== null && !query && <MenuItem name={allLabel} on={value === null} onPick={() => pick(null)} />}
          {shown.map(o => <MenuItem key={o.id} name={o.name} on={o.id === value} onPick={() => pick(o.id)} />)}
          {shown.length === 0 && <div className="menu-empty">Không có kết quả</div>}
        </div>
      )}
    </div>
  )
}

function MenuItem({ name, on, onPick }: { name: string; on: boolean; onPick: () => void }) {
  return (
    <button role="option" aria-selected={on} className={'menu-item' + (on ? ' on' : '')} onClick={onPick}>
      <span>{name}</span>
      {on && <CheckIcon size={16} />}
    </button>
  )
}
