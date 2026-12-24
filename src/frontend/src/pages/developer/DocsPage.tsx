import copy from '../../assets/developer/copy.svg'
import { CopyButton, PageHead } from './ui'

const header = 'X-API-Key: $CSD_API_KEY'

const request = `curl -X POST https://api.example.com/api/v1/similarity/scans \\
  -H "X-API-Key: $CSD_API_KEY" \\
  -H "Content-Type: application/json" \\
  -d '{
    "assignment_id": "BT01",
    "language": "python",
    "submissions": [
      {"submission_id":"sub_001","student_id":"SV01","source_code":"..."},
      {"submission_id":"sub_014","student_id":"SV14","source_code":"..."}
    ]
  }'`

const accepted = '{ "scan_id": "scan_2026_001", "status": "processing" }'

const done = `{
  "scan_id": "scan_2026_001",
  "status": "done",
  "results": [{
    "submission_id": "sub_001",
    "student_id": "SV01",
    "max_similarity": 86.5,
    "matched_with_submission_id": "sub_014",
    "matched_lines": [{ "from_line": 3, "to_line": 4 }],
    "ai_explanation": "Hai hàm cùng tính bình phương, khác tên tham số.",
    "risk_level": "high",
    "report_url": "https://example.com/reports/scan_2026_001/sub_001"
  }]
}`

const fields = [
  ['assignment_id', 'Có', 'Mã bài tập'],
  ['language', 'Có', 'python hoặc cpp'],
  ['template_code', 'Không', 'Phần khung dùng chung, được loại khỏi kết quả so sánh'],
  ['submissions[]', 'Có', 'Mỗi bài gồm submission_id, student_id, source_code. Cần ít nhất 2 bài'],
]

const errors = [
  ['400', 'Dữ liệu sai hoặc trùng mã bài. Sửa theo nội dung message'],
  ['401', 'Thiếu hoặc sai khóa API'],
  ['404', 'Không tìm thấy lượt quét'],
  ['413 / 415', 'Yêu cầu quá lớn hoặc sai kiểu nội dung'],
  ['500', 'Lỗi phía máy chủ. Ghi lại thời điểm và scan_id trước khi gửi lại'],
]

export default function DocsPage() {
  return (
    <>
      <PageHead title="Tài liệu API"
        description="Gửi bài nộp để quét trùng lặp, theo dõi lượt quét và đọc kết quả. Địa chỉ máy chủ trong ví dụ chỉ để minh họa." />

      <h2 className="dev-doc-title">1. Xác thực</h2>
      <p className="dev-text">Tạo khóa ở mục API Keys, sau đó gửi kèm trong header X-API-Key của mọi yêu cầu. Đường dẫn gốc: /api/v1/similarity</p>
      <Code label="Header" text={header} />

      <h2 className="dev-doc-title">2. Tạo lượt quét · POST /scans</h2>
      <div className="dev-card dev-table dev-docs-table">
        <table>
          <thead>
            <tr><th style={{ width: 220 }}>Trường</th><th style={{ width: 120 }}>Bắt buộc</th><th>Ý nghĩa</th></tr>
          </thead>
          <tbody>
            {fields.map(([name, required, meaning]) => (
              <tr key={name}><td className="dev-mono">{name}</td><td>{required}</td><td>{meaning}</td></tr>
            ))}
          </tbody>
        </table>
      </div>
      <Code label="Yêu cầu" text={request} />
      <Code label="Phản hồi 202" text={accepted} />

      <h2 className="dev-doc-title">3. Lấy kết quả · GET /scans/{'{scan_id}'}</h2>
      <p className="dev-text">Gọi lại với khoảng chờ tăng dần cho tới khi status là done hoặc failed.</p>
      <Code label="Phản hồi 200" text={done} />

      <h2 className="dev-doc-title">4. Mã lỗi</h2>
      <div className="dev-card dev-table dev-docs-table">
        <table>
          <thead>
            <tr><th style={{ width: 120 }}>HTTP</th><th>Ý nghĩa và cách xử lý</th></tr>
          </thead>
          <tbody>
            {errors.map(([code, meaning]) => (
              <tr key={code}><td className="dev-mono">{code}</td><td>{meaning}</td></tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function Code({ label, text }: { label: string; text: string }) {
  return (
    <div className="dev-code">
      <div>
        <span>{label}</span>
        <CopyButton text={text} icon={copy} />
      </div>
      <pre className="dev-mono">{text}</pre>
    </div>
  )
}
