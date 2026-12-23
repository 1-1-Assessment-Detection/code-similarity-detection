import { useEffect } from 'react'
import { CloseIcon } from './Icons.tsx'

// Hộp thoại giữa màn hình trên lớp phủ tối. Esc hoặc nút X để đóng.
export function Modal({ title, width, onClose, children }: {
  title: string; width: number; onClose: () => void; children: React.ReactNode
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="overlay" onMouseDown={e => { if (e.target === e.currentTarget) onClose() }}>
      <div className="dialog" role="dialog" aria-modal="true" aria-label={title} style={{ width }}>
        <div className="dialog-head">
          <h2>{title}</h2>
          <button className="icon-btn" aria-label="Đóng" onClick={onClose}><CloseIcon /></button>
        </div>
        {children}
      </div>
    </div>
  )
}
