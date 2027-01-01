import { useId, useRef, useState, type DragEvent, type ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { Button } from '../ui/Button'
import { Checkbox } from '../ui/Checkbox'
import { Icon, type IconName } from '../ui/Icon'
import { Input } from '../ui/Input'
import { ScanStep } from '../ui/ScanStep'
import { Select, type SelectOption } from '../ui/Select'
import styles from './ScanCard.module.css'

/** Khung vát hai góc, dùng chung cho form tải tệp và tiến trình quét. */
function Card({ progress, children }: { progress?: boolean; children: ReactNode }) {
  return (
    <div className={styles.container}>
      <div className={cx(styles.card, progress && styles.progressCard)}>
        <div className={styles.stack}>{children}</div>
      </div>
    </div>
  )
}

export type ScanLanguage = 'auto' | 'python' | 'cpp'

const languages: (SelectOption & { value: ScanLanguage })[] = [
  { value: 'auto', label: 'Tự động' },
  { value: 'python', label: 'Python' },
  { value: 'cpp', label: 'C++' },
]

type ScanUploadFormProps = {
  file?: { name: string; size: string }
  /** Có lỗi thì ô tải tệp chuyển đỏ và yêu cầu chọn tệp khác. */
  error?: { title: string; description: string }
  scanName: string
  onScanNameChange: (name: string) => void
  language: ScanLanguage
  onLanguageChange: (language: ScanLanguage) => void
  agreed: boolean
  onAgreedChange: (agreed: boolean) => void
  onFileSelect: (file: File) => void
  onSubmit: () => void
  /** Chưa biết ai đang quét nên chưa gửi được: khóa nút và ghi lý do. */
  checkingSession?: boolean
  /** Chỉ để xem trước trạng thái đang kéo tệp. */
  defaultDragging?: boolean
}

export function ScanUploadForm({
  file,
  error,
  scanName,
  onScanNameChange,
  language,
  onLanguageChange,
  agreed,
  onAgreedChange,
  onFileSelect,
  onSubmit,
  checkingSession = false,
  defaultDragging = false,
}: ScanUploadFormProps) {
  const [dragging, setDragging] = useState(defaultDragging)
  const inputRef = useRef<HTMLInputElement>(null)
  const inputId = useId()

  function selectFrom(files: FileList | null) {
    const selected = files?.[0]
    if (selected) onFileSelect(selected)
  }

  function handleDragLeave(event: DragEvent<HTMLElement>) {
    // Bỏ qua khi con trỏ chỉ đi qua phần tử con bên trong vùng thả.
    if (!event.currentTarget.contains(event.relatedTarget as Node | null)) setDragging(false)
  }

  const hint = 'Tối đa 20 MB. Tệp mã khung nếu có: template.py hoặc template.cpp'
  let icon: IconName = 'upload'
  let title: ReactNode = (
    <>
      <span className={styles.wideOnly}>Kéo và thả tệp ZIP vào đây</span>
      <span className={styles.narrowOnly}>Tệp bài nộp (.zip)</span>
    </>
  )
  let description = hint
  let action = 'Chọn tệp ZIP'

  if (dragging) {
    title = 'Thả tệp ZIP vào đây'
  } else if (error) {
    icon = 'circle-alert'
    title = error.title
    description = error.description
    action = 'Chọn tệp khác'
  } else if (file) {
    icon = 'file-archive'
    title = file.name
    description = file.size
    action = 'Đổi tệp'
  }

  const isEmpty = !file && !error
  const isFilled = Boolean(file) && agreed && !error

  return (
    <Card>
      <form
        className={styles.form}
        onSubmit={(event) => {
          event.preventDefault()
          onSubmit()
        }}
      >
        {/* Kéo thả chỉ là lối tắt cho chuột, bàn phím dùng nút chọn tệp bên trong. */}
        {/* eslint-disable-next-line jsx-a11y/no-noninteractive-element-interactions */}
        <section
          aria-label="Tệp bài nộp"
          className={cx(
            styles.drop,
            dragging ? styles.dragging : error ? styles.dropError : file && styles.dropFilled,
          )}
          onDragEnter={(event) => {
            event.preventDefault()
            setDragging(true)
          }}
          onDragOver={(event) => event.preventDefault()}
          onDragLeave={handleDragLeave}
          onDrop={(event) => {
            event.preventDefault()
            setDragging(false)
            selectFrom(event.dataTransfer.files)
          }}
        >
          <div className={styles.fileRow} role={error && !dragging ? 'alert' : undefined}>
            <span className={styles.fileIcon}>
              <Icon name={icon} size={24} />
            </span>
            <div className={styles.dropText}>
              <p className={styles.fileTitle}>{title}</p>
              <p className={styles.fileDescription}>{description}</p>
            </div>
          </div>
          <label htmlFor={inputId} className="visually-hidden">
            Tệp ZIP bài nộp
          </label>
          <input
            ref={inputRef}
            id={inputId}
            type="file"
            accept=".zip"
            hidden
            onChange={(event) => {
              selectFrom(event.target.files)
              // Để chọn lại đúng tệp cũ vẫn được tính là một lần chọn.
              event.target.value = ''
            }}
          />
          {!dragging && (
            <Button
              variant={isEmpty ? 'primary' : 'secondary'}
              icon={isEmpty ? 'upload' : undefined}
              onClick={() => inputRef.current?.click()}
            >
              {action}
            </Button>
          )}
        </section>

        <div className={styles.fields}>
          <Input
            label="Tên lượt quét"
            placeholder="Mặc định lấy tên tệp ZIP"
            value={scanName}
            onChange={(event) => onScanNameChange(event.target.value)}
          />
          <Select
            label="Ngôn ngữ lập trình"
            options={languages}
            value={language}
            onValueChange={(value) => onLanguageChange(value as ScanLanguage)}
          />
        </div>

        <p className={styles.terms}>
          Khi bạn tải lên file bài nộp, nó sẽ được phân tích trên máy chủ của chúng tôi. Chỉ bạn và
          những người bạn chia sẻ báo cáo mới có thể xem kết quả phân tích.
        </p>
        <Checkbox checked={agreed} onCheckedChange={onAgreedChange}>
          Tôi đồng ý với các điều kiện trên
        </Checkbox>
        <Button
          type="submit"
          size="lg"
          icon="folder-search"
          className={styles.submit}
          disabled={!isFilled || checkingSession}
        >
          {isFilled && checkingSession ? 'Đang kiểm tra đăng nhập' : 'Bắt đầu quét'}
        </Button>
      </form>
    </Card>
  )
}

export type ScanPhase = 'waiting' | 'uploading' | 'scanning' | 'reviewing' | 'finishing' | 'done'

const steps = [
  'Đang upload bài nộp lên hệ thống',
  'Đang quét',
  'Đánh giá của AI',
  'Gần xong',
  'Hoàn tất',
]

/** Số bước đã xong ở mỗi giai đoạn. */
const finishedSteps: Record<ScanPhase, number> = {
  waiting: 0,
  uploading: 0,
  scanning: 1,
  reviewing: 2,
  finishing: 3,
  done: steps.length,
}

type ScanProgressProps = {
  phase: ScanPhase
  fileName: string
  /** Dung lượng tệp, hoặc số bài nộp khi đã xong. */
  detail: string
  /** Ghi chú cạnh bước đang chạy, ví dụ "So sánh 24 bài nộp". */
  note?: string
  onViewResult: () => void
  onScanAnother: () => void
}

export function ScanProgress({
  phase,
  fileName,
  detail,
  note,
  onViewResult,
  onScanAnother,
}: ScanProgressProps) {
  const finished = finishedSteps[phase]
  const waiting = phase === 'waiting'
  const done = phase === 'done'

  return (
    <Card progress>
      <div className={styles.file}>
        <span className={styles.fileIcon}>
          <Icon name="file-archive" size={24} />
        </span>
        <div className={styles.fileText}>
          <p className={styles.fileTitle}>{fileName}</p>
          <p className={styles.fileDescription}>{detail}</p>
        </div>
      </div>

      <div className={cx(styles.progress, waiting && styles.waiting)}>
        {waiting && (
          <>
            <p className={styles.waitingTitle}>
              <Icon name="clock" />
              Đang chờ đến lượt quét
            </p>
            <div className={styles.dots} aria-hidden>
              {Array.from({ length: 41 }, (_, index) => (
                <span key={index} />
              ))}
            </div>
          </>
        )}
        <ol>
          {steps.map((label, index) => (
            <ScanStep
              key={label}
              number={index + 1}
              label={label}
              state={index < finished ? 'done' : index === finished && !waiting ? 'active' : 'pending'}
              note={note}
            />
          ))}
        </ol>
        {!waiting && !done && (
          <p className={styles.progressHint}>Kết quả hiện ngay khi hoàn tất.</p>
        )}
      </div>

      {done && (
        <div className={styles.doneActions}>
          <Button size="lg" onClick={onViewResult}>
            Xem kết quả
          </Button>
          <Button size="lg" variant="secondary" onClick={onScanAnother}>
            Quét tệp khác
          </Button>
        </div>
      )}
    </Card>
  )
}
