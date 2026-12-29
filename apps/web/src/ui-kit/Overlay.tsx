import { useState } from 'react'
import { useParams } from 'react-router'
import { ScanDetailDialog, ShareDialog } from '../components/blocks/ScanDialogs'
import { ConfirmDialog } from '../components/ui/Dialog'
import { PageSizeSelect, type PageSize } from '../components/ui/PageSizeSelect'
import { FilterSelect, Select } from '../components/ui/Select'
import { Toast } from '../components/ui/Toast'
import { languages, times } from './data'
import styles from './UiKit.module.css'

const noop = () => undefined

/**
 * Mỗi trang chỉ mở một lớp nổi. Trang /ui-kit nhúng các trang này bằng iframe.
 * Danh sách chọn bị giữ mở, vì bình thường nó tự đóng khi khung khác nhận focus.
 */
export default function Overlay() {
  const { id } = useParams()
  const [open, setOpen] = useState(true)
  const [pageSize, setPageSize] = useState<PageSize>(10)
  const openProps = { open, onOpenChange: setOpen }

  if (id === 'select') {
    return (
      <div className={styles.overlayPage}>
        <Select label="Ngôn ngữ lập trình" options={languages} defaultValue="auto" open />
      </div>
    )
  }
  if (id === 'filter') {
    return (
      <div className={styles.overlayPage}>
        <FilterSelect label="Thời gian" options={times} defaultValue="today" open />
      </div>
    )
  }
  if (id === 'page-size') {
    return (
      <div className={`${styles.overlayPage} ${styles.overlayBottom}`}>
        <div className={styles.overlayPagination}>
          <PageSizeSelect value={pageSize} onValueChange={setPageSize} open />
        </div>
      </div>
    )
  }
  if (id === 'confirm') {
    return (
      <ConfirmDialog
        {...openProps}
        title="Xóa lượt quét này?"
        description="BT01-QuickSort và kết quả quét sẽ bị xóa. Người được bạn chia sẻ cũng không xem được nữa. Không thể hoàn tác."
        confirmLabel="Xóa lượt quét"
        onConfirm={noop}
      />
    )
  }
  if (id === 'share') {
    return (
      <ShareDialog
        {...openProps}
        name="BT02-LichSuDuyetWeb"
        url="https://csd.example.com/share/scan_8f3c1a9b2e7d"
        onCopy={noop}
      />
    )
  }
  if (id === 'toast') {
    return (
      <Toast
        {...openProps}
        duration={Infinity}
        message="Đã sao chép liên kết chia sẻ vào bộ nhớ tạm."
      />
    )
  }
  if (id === 'detail-done' || id === 'detail-scanning' || id === 'detail-failed') {
    const failed = id === 'detail-failed'
    return (
      <ScanDetailDialog
        {...openProps}
        name={failed ? 'BT01-QuickSort-NhomB' : 'BT02-LichSuDuyetWeb'}
        time={failed ? '20/12/2026 lúc 15:51 (GMT+7)' : '27/12/2026 lúc 09:42 (GMT+7)'}
        state={failed ? 'failed' : id === 'detail-done' ? 'done' : 'scanning'}
        onDelete={noop}
        onShare={noop}
        onDownload={noop}
        onViewResult={noop}
        onRescan={noop}
      />
    )
  }
  return <p>Không có lớp nổi tên này.</p>
}
