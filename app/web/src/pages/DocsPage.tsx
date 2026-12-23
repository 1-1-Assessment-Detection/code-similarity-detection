import { useState } from 'react'
import { CopyIcon } from '../components/Icons.tsx'
import { fieldsOf } from '../format.ts'
// Sinh bằng `npm run docs:sync` (Swagger của backend + docs/api/examples)
import openapi from '../docs-data/openapi.json'
import postRequest from '../docs-data/examples/post-scan.request.json'
import postResponse from '../docs-data/examples/post-scan.response.json'
import getDone from '../docs-data/examples/get-scan.response-done.json'
import statusCodes from '../docs-data/examples/http-status-codes.json'

const HOST = 'https://api.example.com'

// Ý nghĩa từng trường (tên và bắt buộc lấy từ Swagger)
const MEANING: Record<string, string> = {
  assignment_id: 'Mã bài tập',
  language: 'python hoặc cpp',
  template_code: 'Phần khung dùng chung, được loại khỏi kết quả so sánh',
  submissions: 'Mỗi bài gồm submission_id, student_id, source_code. Cần ít nhất 2 bài',
}

// Cách xử lý thêm cho từng mã lỗi (ý nghĩa lấy từ http-status-codes.json)
const HANDLING: Record<number, string> = {
  400: 'Sửa theo nội dung message.',
  401: 'Kiểm tra header X-API-Key, khóa có thể đã bị thu hồi.',
  429: 'Chờ một lúc rồi gửi lại.',
  500: 'Ghi lại thời điểm và scan_id trước khi gửi lại.',
  503: 'Thử lại sau ít phút.',
}

const curl = [
  `curl -X POST ${HOST}${postRequest.path} \\`,
  '  -H "X-API-Key: $CSD_API_KEY" \\',
  '  -H "Content-Type: application/json" \\',
  `  -d '${JSON.stringify(postRequest.body, null, 2).replace(/'/g, "'\\''")}'`,
].join('\n')

// Figma 03
export function DocsPage() {
  const fields = fieldsOf(openapi, 'CreateScanRequest')
  const errors = statusCodes.filter(c => c.http_status >= 400)

  return (
    <>
      <header className="page-head">
        <div>
          <h1>Tài liệu API</h1>
          <p className="lead">
            Gửi bài nộp để quét trùng lặp, theo dõi lượt quét và đọc kết quả. Địa chỉ máy chủ trong ví dụ chỉ để minh họa.
          </p>
        </div>
      </header>

      <h2 className="doc-title">1. Xác thực</h2>
      <p className="body">
        Tạo khóa ở mục <a className="text-link" href="#/keys">API Keys</a>, sau đó gửi kèm trong header <code>X-API-Key</code> của
        mọi yêu cầu. Đường dẫn gốc: <code>/api/v1/similarity</code>
      </p>
      <CodeBlock title="Header" code="X-API-Key: $CSD_API_KEY" />

      <h2 className="doc-title">2. Tạo lượt quét · POST /scans</h2>
      <div className="card table-wrap">
        <table className="table doc-table">
          <thead><tr><th>Trường</th><th>Bắt buộc</th><th>Ý nghĩa</th></tr></thead>
          <tbody>
            {fields.map(f => (
              <tr key={f.name}>
                <td className="mono">{f.name}{f.type.endsWith('[]') ? '[]' : ''}</td>
                <td>{f.required ? 'Có' : 'Không'}</td>
                <td className="wrap">{MEANING[f.name] ?? ''}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <CodeBlock title="Yêu cầu" code={curl} />
      <CodeBlock title={`Phản hồi ${postResponse.http_status}`} code={JSON.stringify(postResponse.body, null, 2)} />

      <h2 className="doc-title">3. Lấy kết quả · GET /scans/{'{scan_id}'}</h2>
      <p className="body">Gọi lại với khoảng chờ tăng dần cho tới khi status là done hoặc failed.</p>
      <CodeBlock title={`Phản hồi ${getDone.http_status}`} code={JSON.stringify(getDone.body, null, 2)} />

      <h2 className="doc-title">4. Mã lỗi</h2>
      <div className="card table-wrap">
        <table className="table doc-table">
          <thead><tr><th>HTTP</th><th>Ý nghĩa và cách xử lý</th></tr></thead>
          <tbody>
            {errors.map(c => (
              <tr key={c.http_status}>
                <td className="mono">{c.http_status}</td>
                <td className="wrap">{c.description}{HANDLING[c.http_status] ? ` ${HANDLING[c.http_status]}` : ''}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function CodeBlock({ title, code }: { title: string; code: string }) {
  const [copied, setCopied] = useState(false)
  const copy = () => navigator.clipboard.writeText(code).then(() => {
    setCopied(true)
    setTimeout(() => setCopied(false), 1500)
  }, () => setCopied(false))
  return (
    <div className="code-block">
      <div className="code-head">
        <span>{title}</span>
        {copied && <span className="ok" role="status">Đã chép</span>}
        <button className="icon-btn" aria-label={`Sao chép ${title}`} onClick={copy}><CopyIcon size={16} /></button>
      </div>
      <pre><code>{code}</code></pre>
    </div>
  )
}
