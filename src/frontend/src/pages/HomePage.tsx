import { useRef, useState } from 'react'
import { recentScans } from '../mockData'

export default function HomePage({ onView }: { onView: () => void }) {
  const input = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState<File | null>(null)
  const [assignment, setAssignment] = useState('')
  const [lang, setLang] = useState<'Python' | 'C++'>('Python')
  const [showTemplate, setShowTemplate] = useState(false)

  const pick = () => input.current?.click()

  return (
    <main className="main">
      <input ref={input} type="file" accept=".zip" hidden
        onChange={(e) => setFile(e.target.files?.[0] ?? null)} />
      <div className="hero">
        <h1>Quét tương đồng mã nguồn</h1>
        <p>Tải lên bài nộp Python hoặc C++ để tìm các đoạn mã tương đồng.</p>
      </div>

      {!file ? (
        <>
          <button className="cta" onClick={pick}>Chọn tệp ZIP</button>
          <p className="cta-note">hoặc kéo thả ZIP vào đây · tối đa 20 MB</p>
        </>
      ) : (
        <div className="form">
          <div className="file">
            <span>{file.name}</span>
            <button onClick={pick}>Đổi tệp</button>
          </div>
          <div className="fields">
            <label className="field">
              Mã bài tập
              <input value={assignment} placeholder="VD: BT01" onChange={(e) => setAssignment(e.target.value)} />
            </label>
            <div className="seg">
              {(['Python', 'C++'] as const).map((l) => (
                <button key={l} className={lang === l ? 'on' : ''} onClick={() => setLang(l)}>{l}</button>
              ))}
            </div>
          </div>
          <button className="more" onClick={() => setShowTemplate(!showTemplate)}>
            {showTemplate ? '▾' : '▸'} Thêm code khung (không bắt buộc)
          </button>
          {showTemplate && <textarea className="template" placeholder="Dán code khung của giảng viên..." />}
          <button className="go" disabled={!assignment.trim()}>Bắt đầu quét</button>
          {!assignment.trim() && <p className="hint">Nhập mã bài tập để bắt đầu</p>}
        </div>
      )}

      <section className="recent">
        <h2>Lượt quét gần đây</h2>
        <div className="card">
          <table>
            <thead>
              <tr><th>Bài tập</th><th>Trạng thái</th><th>Số bài</th><th>Thời gian tạo</th><th>Kết quả</th></tr>
            </thead>
            <tbody>
              {recentScans.map((s) => (
                <tr key={s.scanId}>
                  <td><span className="strong">{s.assignmentId}</span><span className="sub">{s.scanId} · {s.language}</span></td>
                  <td className="status-done">{s.status}</td>
                  <td>{s.total}</td>
                  <td>{s.createdAt}</td>
                  <td><a onClick={onView}>Xem</a></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  )
}
