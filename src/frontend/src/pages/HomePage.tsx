import { useEffect, useRef, useState } from 'react'
import { formatTime, listScans, uploadZip, type ScanListItem } from '../api'

// Cùng giới hạn với backend (MaxZipBytes trong AnalysisController)
const MAX_ZIP_BYTES = 20 * 1024 * 1024

interface Props { signedIn: boolean; onLogin: () => void; onView: (scanId: string) => void }

export default function HomePage({ signedIn, onLogin, onView }: Props) {
  const input = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState<File | null>(null)
  const [busy, setBusy] = useState(false)
  const [dragging, setDragging] = useState(false)
  const [error, setError] = useState('')
  const [scans, setScans] = useState<ScanListItem[]>([])
  const [listError, setListError] = useState('')

  useEffect(() => {
    if (!signedIn) return
    listScans().then((r) => setScans(r.items)).catch((e: Error) => setListError(e.message))
  }, [signedIn])

  const start = async () => {
    if (!file) return
    setBusy(true)
    setError('')
    try {
      const result = await uploadZip(file)
      onView(result.scan_id)
    } catch (e) {
      setError((e as Error).message)
      setBusy(false)
    }
  }

  // Dùng chung cho chọn tệp và kéo thả: tệp quá lớn thì báo ngay, không tải lên
  const pick = (picked: File) => {
    if (picked.size > MAX_ZIP_BYTES) {
      const size = (picked.size / 1024 / 1024).toFixed(1)
      window.alert(`Tệp "${picked.name}" nặng ${size} MB, vượt quá giới hạn 20 MB. Vui lòng chọn tệp nhỏ hơn.`)
      return
    }
    setFile(picked)
    setError('')
  }

  // Kéo thả: thả file vào bất kỳ đâu trong trang
  const onDrop = (e: React.DragEvent) => {
    e.preventDefault()
    setDragging(false)
    if (busy) return
    const dropped = e.dataTransfer.files[0]
    if (!dropped) return
    if (!dropped.name.toLowerCase().endsWith('.zip')) {
      setError('Chỉ nhận tệp .zip')
      return
    }
    pick(dropped)
  }

  return (
    <main
      className={dragging ? 'main dragging' : 'main'}
      onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
      onDragLeave={(e) => { if (!e.currentTarget.contains(e.relatedTarget as Node)) setDragging(false) }}
      onDrop={onDrop}
    >
      <input ref={input} type="file" accept=".zip" hidden
        onChange={(e) => {
          const picked = e.target.files?.[0]
          e.target.value = '' // để chọn lại đúng tệp đó vẫn được kiểm tra và báo lại
          if (picked) pick(picked)
        }} />
      <div className="hero">
        <h1>Quét tương đồng mã nguồn</h1>
        <p>Tải lên bài nộp Python hoặc C++ để tìm các đoạn mã tương đồng.</p>
      </div>

      {!file ? (
        <>
          <div className="dropzone">
            <p>{dragging ? 'Thả tệp ZIP vào đây' : 'Kéo và thả tệp ZIP vào đây'}</p>
            <span>hoặc</span>
            <button className="cta" onClick={() => input.current?.click()}>Chọn tệp ZIP</button>
          </div>
          {error && <p className="error">{error}</p>}
          <p className="cta-note">Tối đa 20 MB · file code khung đặt tên template trong ZIP</p>
        </>
      ) : (
        <div className="form">
          <div className="file">
            <span>{file.name}</span>
            <button onClick={() => input.current?.click()} disabled={busy}>Đổi tệp</button>
          </div>
          <button className="go" onClick={start} disabled={busy}>{busy ? 'Đang quét...' : 'Bắt đầu quét'}</button>
          {error && <p className="error">{error}</p>}
        </div>
      )}

      {!signedIn && (
        <p className="meta"><a onClick={onLogin}>Đăng nhập</a> để lưu lại và xem lại các lượt quét cũ.</p>
      )}

      {signedIn && <section className="recent">
        <h2>Lượt quét gần đây</h2>
        <div className="card">
          <table>
            <thead>
              <tr><th>Tên lượt quét</th><th>Trạng thái</th><th>Số bài</th><th>Thời gian tạo</th><th>Kết quả</th></tr>
            </thead>
            <tbody>
              {scans.map((s) => (
                <tr key={s.scan_id}>
                  <td><span className="strong">{s.name || s.scan_id}</span><span className="sub">{s.scan_id} · {s.language}</span></td>
                  <td className={s.status === 'done' ? 'status-done' : ''}>{s.status === 'done' ? 'Hoàn tất' : s.status}</td>
                  <td>{s.submission_count}</td>
                  <td>{formatTime(s.created_at)}</td>
                  <td><a onClick={() => onView(s.scan_id)}>Xem</a></td>
                </tr>
              ))}
              {scans.length === 0 && (
                <tr><td colSpan={5} className="empty">{listError || 'Chưa có lượt quét nào.'}</td></tr>
              )}
            </tbody>
          </table>
        </div>
      </section>}
    </main>
  )
}
