import { useEffect, type ReactNode } from 'react'
import { useLocation } from 'react-router'
import { PageHeader } from '../../components/blocks/PageHeader'
import { SegmentGroup, SegmentLink } from '../../components/ui/Segments'
import { Table, type Column } from '../../components/ui/Table'
import { CodeBlock } from './CodeBlock'
import {
  authHeader,
  createRequest,
  createResponse,
  errors,
  requestFields,
  responseFields,
  resultRequest,
  resultResponse,
  sections,
  type SectionId,
} from './content'
import styles from './DocsPage.module.css'
import { FieldList } from './FieldList'

const errorColumns: Column<(typeof errors)[number]>[] = [
  { key: 'code', header: 'HTTP', cell: (row) => <code className={styles.code}>{row.code}</code> },
  { key: 'meaning', header: 'Ý nghĩa và cách xử lý', cell: (row) => row.meaning },
]

export function DocsPage() {
  const { hash, key } = useLocation()
  const current = hash.slice(1) || sections[0].id

  // `key` đổi sau mỗi lần bấm, nên bấm lại đúng mục đang chọn vẫn cuộn tới.
  useEffect(() => {
    if (hash) document.getElementById(hash.slice(1))?.scrollIntoView()
  }, [hash, key])

  return (
    <div className={styles.page}>
      <PageHeader
        title="Tài liệu API"
        description="Gửi bài nộp để quét trùng lặp, theo dõi lượt quét và đọc kết quả. Địa chỉ máy chủ trong ví dụ chỉ để minh họa."
      />

      <SegmentGroup role="navigation" aria-label="Mục trong tài liệu">
        {sections.map(({ id, label }) => (
          <SegmentLink key={id} to={`#${id}`} active={id === current}>
            {label}
          </SegmentLink>
        ))}
      </SegmentGroup>

      <div>
        <DocSection
          id="xac-thuc"
          title="Xác thực"
          description="Tạo khóa ở mục Khóa API, rồi gửi kèm trong header X-API-Key của mọi yêu cầu."
          examples={<CodeBlock title="Header" code={authHeader} />}
        />
        <DocSection
          id="tao-luot-quet"
          title="Tạo lượt quét"
          endpoint="POST /api/v1/similarity/scans"
          description="Gửi các bài nộp để quét trùng lặp. Hệ thống xử lý nền, dùng scan_id trả về để lấy kết quả."
          examples={
            <>
              <CodeBlock title="Yêu cầu" code={createRequest} />
              <CodeBlock title="Phản hồi 202" code={createResponse} />
            </>
          }
        >
          <FieldList title="Trường gửi lên" fields={requestFields} />
        </DocSection>
        <DocSection
          id="lay-ket-qua"
          title="Lấy kết quả"
          endpoint="GET /api/v1/similarity/scans/{scan_id}"
          description="Gọi lại với khoảng chờ tăng dần cho tới khi status là done hoặc failed."
          examples={
            <>
              <CodeBlock title="Yêu cầu" code={resultRequest} />
              <CodeBlock title="Phản hồi 200" code={resultResponse} />
            </>
          }
        >
          <FieldList title="Trường trả về" fields={responseFields} />
        </DocSection>
        <section id="ma-loi" className={styles.errors}>
          <h2 className={styles.title}>Mã lỗi</h2>
          <Table caption="Mã lỗi" columns={errorColumns} rows={errors} rowKey={(row) => row.code} />
        </section>
      </div>
    </div>
  )
}

type DocSectionProps = {
  id: SectionId
  title: string
  endpoint?: string
  description: string
  examples: ReactNode
  children?: ReactNode
}

/** Bên trái là mô tả và danh sách trường, bên phải là mã ví dụ. */
function DocSection({ id, title, endpoint, description, examples, children }: DocSectionProps) {
  return (
    <section id={id} className={styles.section}>
      <div className={styles.info}>
        <div className={styles.intro}>
          <h2 className={styles.title}>{title}</h2>
          {endpoint && <code className={styles.endpoint}>{endpoint}</code>}
          <p>{description}</p>
        </div>
        {children}
      </div>
      <div className={styles.examples}>{examples}</div>
    </section>
  )
}
