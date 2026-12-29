import { IconButton } from '../../components/ui/IconButton'
import { Slider } from '../../components/ui/Slider'
import { Switch } from '../../components/ui/Switch'
import { DEFAULT_THRESHOLD } from '../../lib/report'
import styles from './ReportSettings.module.css'

type ReportSettingsProps = {
  threshold: number
  onThresholdChange: (threshold: number) => void
  hideNames: boolean
  onHideNamesChange: (hide: boolean) => void
  onClose: () => void
}

export function ReportSettings({
  threshold,
  onThresholdChange,
  hideNames,
  onHideNamesChange,
  onClose,
}: ReportSettingsProps) {
  return (
    <aside className={styles.panel} aria-label="Cài đặt báo cáo">
      <header className={styles.header}>
        <div>
          <h2>Cài đặt báo cáo</h2>
          <p>Áp dụng cho mọi mục của báo cáo này.</p>
        </div>
        <IconButton icon="x" label="Đóng" tone="strong" className={styles.close} onClick={onClose} />
      </header>
      <section className={styles.section}>
        <h3>Ngưỡng giống nhau</h3>
        <p>Cặp giống nhau từ mức này trở lên mới được đưa vào danh sách cần xem.</p>
        <div className={styles.threshold}>
          <span>{threshold}%</span>
          <Slider
            label="Ngưỡng giống nhau"
            value={threshold}
            onValueChange={onThresholdChange}
            className={styles.slider}
          />
        </div>
        <button
          type="button"
          className={styles.reset}
          onClick={() => onThresholdChange(DEFAULT_THRESHOLD)}
        >
          Đặt lại về {DEFAULT_THRESHOLD}%
        </button>
      </section>
      <section className={styles.section}>
        <h3>Ẩn tên sinh viên</h3>
        <p>Thay tên bài nộp bằng mã ẩn danh, dùng khi trình chiếu hoặc chia sẻ.</p>
        <Switch label="Ẩn tên sinh viên" checked={hideNames} onCheckedChange={onHideNamesChange} />
      </section>
    </aside>
  )
}
