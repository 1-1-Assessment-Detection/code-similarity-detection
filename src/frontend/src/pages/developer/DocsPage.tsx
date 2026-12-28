import { useEffect, useMemo, useState } from 'react'
import copy from '../../assets/developer/copy.svg'
import { endpointsOf, errorsOf, linesOfField, tokensOf, type Endpoint, type Field, type OpenApiDoc } from './docsView'
import { getDocs } from './portalApi'
import { toast } from './toast'
import { CopyButton, Method, PageHead } from './ui'

export default function DocsPage() {
  const [doc, setDoc] = useState<OpenApiDoc | null>(null)
  const [failed, setFailed] = useState(false)
  useEffect(() => { getDocs().then(setDoc, (e: Error) => { setFailed(true); toast(e.message, 'error') }) }, [])
  const endpoints = useMemo(() => (doc ? endpointsOf(doc) : []), [doc])

  const sections = useMemo((): { id: string; label: string; method?: string }[] => [
    { id: 'doc-auth', label: 'Authentication' },
    ...endpoints.map((e, i) => ({ id: `doc-endpoint-${i}`, label: e.title, method: e.method })),
    ...(doc ? [{ id: 'doc-errors', label: 'Error codes' }] : []),
  ], [doc, endpoints])
  const active = useActiveSection(sections)

  return (
    <>
      <PageHead title="Tài liệu API"
        description="Gửi bài nộp để quét trùng lặp, theo dõi lượt quét và đọc kết quả. Địa chỉ máy chủ trong ví dụ chỉ để minh họa." />

      {/* Địa chỉ trang dùng #/..., nên mục lục cuộn bằng nút thay vì liên kết #mục */}
      <nav className="dev-toc" aria-label="Mục lục">
        {sections.map((s) => (
          <button key={s.id} type="button" aria-current={active === s.id ? 'true' : undefined}
            onClick={() => document.getElementById(s.id)?.scrollIntoView()}>{s.method && <><Method name={s.method} />{' '}</>}{s.label}</button>
        ))}
      </nav>

      <section id="doc-auth" className="dev-doc">
        <div className="dev-doc-text">
          <h2>Authentication</h2>
          <p>Tạo khóa ở mục Khóa API, sau đó gửi kèm trong header <code>X-API-Key</code> của mọi yêu cầu.</p>
        </div>
        <Code label="Header" text="X-API-Key: $CSD_API_KEY" />
      </section>

      {!doc && <p className="dev-loading">{failed ? 'Không tải được tài liệu' : 'Đang tải…'}</p>}

      {endpoints.map((e, i) => <EndpointDoc key={e.method + e.path} id={`doc-endpoint-${i}`} endpoint={e} />)}

      {doc && (
        <section id="doc-errors" className="dev-doc-errors">
          <h2>Error codes</h2>
          <div className="dev-fields dev-errors">
            <table>
              <thead><tr><th>Code</th><th>Description</th></tr></thead>
              <tbody>
                {errorsOf(doc).map(([code, meaning]) => (
                  <tr key={code}><td><code>{code}</code></td><td>{meaning}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </>
  )
}

function EndpointDoc({ id, endpoint: e }: { id: string; endpoint: Endpoint }) {
  // Trường đang rê chuột: dòng tương ứng trong ví dụ bên cạnh sáng lên
  const [sent, setSent] = useState<string | null>(null)
  const [received, setReceived] = useState<string | null>(null)
  const hasBody = e.requestFields.length > 0
  const request = <Code label="Example request" text={e.requestExample} field={sent} />
  return (
    <section id={id} className="dev-endpoint">
      <h2>{e.title}</h2>
      <p className="dev-lead">{e.description}</p>
      <div className="dev-path dev-mono" data-method={e.method}>
        <Method name={e.method} />
        <span>{e.path}</span>
        <CopyButton text={e.path} icon={copy} />
      </div>
      {/* Mỗi khung code nằm riêng trong hàng của nó: khi cuộn chỉ bám tới hết hàng, không đè sang khung kế tiếp */}
      {hasBody && (
        <div className="dev-doc">
          <div className="dev-doc-text">
            <Fields title="Request" fields={e.requestFields} showRequired onHover={setSent} />
          </div>
          {request}
        </div>
      )}
      <div className="dev-doc">
        <div className="dev-doc-text">
          <Fields title="Response" fields={e.success.fields} onHover={setReceived} />
        </div>
        {/* Không có trường gửi lên thì khung yêu cầu nằm ngay trên khung phản hồi, bên trái không bị trống */}
        <div className="dev-code-stack">
          {!hasBody && request}
          <Code label="Example response" status={e.success.code} text={e.success.example} field={received} />
        </div>
      </div>
    </section>
  )
}

// Kiểu dữ liệu cùng màu với giá trị trong khung code; phần "| null" để xám
function TypeName({ type }: { type: string }) {
  const [base, ...rest] = type.split(' | ')
  const kind = base === 'string' ? 'string' : base === 'array' || base === 'object' ? 'key' : 'value'
  return <span className="dev-mono"><b className={`tok-${kind}`}>{base}</b>{rest.map((r) => ` | ${r}`)}</span>
}

type FieldsProps = {
  fields: Field[]
  showRequired?: boolean
  onHover: (field: string | null) => void
}

function Fields({ title, ...props }: FieldsProps & { title: string }) {
  return (
    <div className="dev-fields" onPointerLeave={() => props.onHover(null)}>
      <h3>{title}</h3>
      {/* Cây trường: gốc là body, đường kẻ rẽ nhánh ra từng trường */}
      <div className="dev-tree">
        <div className="dev-field" onPointerEnter={() => props.onHover(null)}><code>body</code><TypeName type="object" /></div>
        <FieldList {...props} parent="" />
      </div>
    </div>
  )
}

// Các trường ngay dưới parent; trường nào có trường con thì tự gọi lại danh sách này
function FieldList({ parent, ...props }: FieldsProps & { parent: string }) {
  const own = props.fields.filter((f) => f.name.startsWith(parent) && !f.name.slice(parent.length).includes('.'))
  return <ul>{own.map((f) => <FieldItem key={f.name} field={f} {...props} />)}</ul>
}

function FieldItem({ field: f, ...props }: FieldsProps & { field: Field }) {
  const [open, setOpen] = useState(false)
  const hasChildren = props.fields.some((x) => x.name.startsWith(f.name + '.'))
  const name = <code>{f.name.split('.').at(-1)}</code>
  return (
    <li>
      <div className="dev-field" onPointerEnter={() => props.onHover(f.name)}>
        {hasChildren
          ? (
            <button type="button" aria-expanded={open} onClick={() => setOpen(!open)}>
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="m6 9 6 6 6-6" />
              </svg>
              {name}
            </button>
          )
          : name}
        <TypeName type={f.type} />
        {props.showRequired && <small data-required={f.required || undefined}>{f.required ? 'required' : 'optional'}</small>}
        <p>{f.meaning}</p>
      </div>
      {/* inert: đang thu gọn thì không Tab vào được */}
      {hasChildren && <div className="dev-field-kids" data-open={open || undefined} inert={!open}><FieldList {...props} parent={f.name + '.'} /></div>}
    </li>
  )
}

function Code({ label, status, text, field = null }: { label: string; status?: string; text: string; field?: string | null }) {
  const lines = useMemo(() => text.split('\n').map(tokensOf), [text])
  const hot = useMemo(() => new Set(field ? linesOfField(text, field) : []), [text, field])
  return (
    <div className="dev-code">
      <div className="dev-code-head">
        <span>{label}{status && <b className="dev-mono">{status}</b>}</span>
        <CopyButton text={text} icon={copy} />
      </div>
      <pre className="dev-mono" data-focus={hot.size > 0 || undefined} tabIndex={0} aria-label={label}>
        {lines.map((tokens, i) => (
          <span key={i} className="dev-line" data-hot={hot.has(i) || undefined}>
            <span>{tokens.map((t, j) => t.kind ? <i key={j} className={`tok-${t.kind}`}>{t.text}</i> : t.text)}{'\n'}</span>
          </span>
        ))}
      </pre>
    </div>
  )
}

// Mục đang đọc: mục cuối cùng đã lên tới gần đầu trang; cuộn hết trang thì là mục cuối
function useActiveSection(sections: { id: string }[]) {
  const [active, setActive] = useState(sections[0].id)
  useEffect(() => {
    const update = () => {
      const atEnd = window.scrollY > 0 && window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2
      const passed = sections.filter((s) => (document.getElementById(s.id)?.getBoundingClientRect().top ?? Infinity) <= 120)
      setActive((atEnd ? sections.at(-1) : passed.at(-1))?.id ?? sections[0].id)
    }
    update()
    window.addEventListener('scroll', update, { passive: true })
    window.addEventListener('resize', update)
    return () => {
      window.removeEventListener('scroll', update)
      window.removeEventListener('resize', update)
    }
  }, [sections])
  return active
}
