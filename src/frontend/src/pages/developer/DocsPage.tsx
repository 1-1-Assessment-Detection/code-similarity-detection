import { useEffect, useState } from 'react'
import copy from '../../assets/developer/copy.svg'
import { endpointsOf, errorsOf, type Field, type OpenApiDoc } from './docsView'
import { getDocs } from './portalApi'
import { CopyButton, PageHead } from './ui'

export default function DocsPage() {
  const [doc, setDoc] = useState<OpenApiDoc | null>(null)
  const [error, setError] = useState('')
  useEffect(() => { getDocs().then(setDoc, (e: Error) => setError(e.message)) }, [])
  const endpoints = doc ? endpointsOf(doc) : []

  return (
    <>
      <PageHead title="Tài liệu API"
        description="Gửi bài nộp để quét trùng lặp, theo dõi lượt quét và đọc kết quả. Địa chỉ máy chủ trong ví dụ chỉ để minh họa." />

      <h2 className="dev-doc-title">1. Xác thực</h2>
      <p className="dev-text">Tạo khóa ở mục API Keys, sau đó gửi kèm trong header X-API-Key của mọi yêu cầu.</p>
      <Code label="Header" text="X-API-Key: $CSD_API_KEY" />

      {error && <p className="dev-error" role="alert">Không tải được tài liệu. {error}</p>}
      {!doc && !error && <p className="dev-text">Đang tải…</p>}

      {endpoints.map((e, i) => (
        <section key={e.method + e.path} className="dev-doc-section">
          <h2 className="dev-doc-title">{i + 2}. {e.title}</h2>
          <p className="dev-mono dev-doc-path">{e.method} {e.path}</p>
          <p className="dev-text">{e.description}</p>
          {e.requestFields.length > 0 && <Fields fields={e.requestFields} showRequired />}
          <Code label="Yêu cầu" text={e.requestExample} />
          <Code label={`Phản hồi ${e.success.code}`} text={e.success.example} />
          <Fields fields={e.success.fields} />
        </section>
      ))}

      {doc && (
        <>
          <h2 className="dev-doc-title">{endpoints.length + 2}. Mã lỗi</h2>
          <div className="dev-card dev-table dev-docs-table">
            <table>
              <thead>
                <tr><th style={{ width: 120 }}>HTTP</th><th>Ý nghĩa và cách xử lý</th></tr>
              </thead>
              <tbody>
                {errorsOf(doc).map(([code, meaning]) => (
                  <tr key={code}><td className="dev-mono">{code}</td><td>{meaning}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  )
}

function Fields({ fields, showRequired = false }: { fields: Field[]; showRequired?: boolean }) {
  return (
    <div className="dev-card dev-table dev-docs-table">
      <table>
        <thead>
          <tr>
            <th style={{ width: 300 }}>{showRequired ? 'Trường gửi lên' : 'Trường trả về'}</th>
            {showRequired && <th style={{ width: 100 }}>Bắt buộc</th>}
            <th>Ý nghĩa</th>
          </tr>
        </thead>
        <tbody>
          {fields.map((f) => (
            <tr key={f.name}>
              <td className="dev-mono">{f.name}</td>
              {showRequired && <td>{f.required ? 'Có' : 'Không'}</td>}
              <td>{f.meaning}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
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
