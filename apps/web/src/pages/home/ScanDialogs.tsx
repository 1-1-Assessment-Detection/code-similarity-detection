import { useState } from 'react'
import { ScanDetailDialog, ShareDialog } from '../../components/blocks/ScanDialogs'
import { ConfirmDialog } from '../../components/ui/Dialog'
import { NoticeDialog } from '../../components/ui/NoticeDialog'
import { Toast } from '../../components/ui/Toast'
import { formatTimeLong } from '../../lib/format'
import { shareUrl, useCopyLink } from '../../lib/shareLink'
import { useZipDownload } from '../../lib/useZipDownload'
import type { ScanEntry } from './useScanList'

const notices = {
  deleteAccount: {
    title: 'Chưa xóa được lượt quét',
    text: 'Máy chủ chưa hỗ trợ xóa lượt quét đã lưu trong tài khoản.',
  },
  deleteRunning: {
    title: 'Lượt quét đang chạy',
    text: 'Chờ quét xong rồi hãy xóa lượt quét này.',
  },
  shareAccount: {
    title: 'Chưa chia sẻ được lượt quét',
    text: 'Lượt quét lưu trong tài khoản hiện chỉ mình bạn xem được. Máy chủ chưa hỗ trợ mở quyền xem cho người khác.',
  },
}

type Popup = 'detail' | 'share' | 'delete' | 'download' | keyof typeof notices
type OpenPopup = { item: ScanEntry; popup: Popup; fromDetail: boolean }

type ScanDialogsProps = {
  /** Khách thì chia sẻ và xóa được ngay, vì lượt quét không gắn với tài khoản nào. */
  isGuest: boolean
  onView: (item: ScanEntry) => void
  onRescan: (item: ScanEntry) => void
  onRemove: (item: ScanEntry) => void
}

/** Mỗi lúc chỉ mở một hộp thoại. Mở từ hộp chi tiết thì đóng xong sẽ quay lại hộp đó. */
export function useScanDialogs({ isGuest, onView, onRescan, onRemove }: ScanDialogsProps) {
  const [opened, setOpened] = useState<OpenPopup>()
  const { copied, setCopied, copy } = useCopyLink()
  const zip = useZipDownload()

  const show = (item: ScanEntry, popup: Popup) =>
    setOpened({ item, popup, fromDetail: opened?.popup === 'detail' })
  const close = () =>
    setOpened(opened?.fromDetail ? { ...opened, popup: 'detail', fromDetail: false } : undefined)

  const share = (item: ScanEntry) => show(item, isGuest ? 'share' : 'shareAccount')
  const remove = (item: ScanEntry) =>
    show(item, item.state === 'scanning' ? 'deleteRunning' : isGuest ? 'delete' : 'deleteAccount')

  async function download(item: ScanEntry) {
    if (await zip.download(item.id, item.name)) return
    // Trong lúc tải, người dùng có thể đã đóng hộp chi tiết hoặc mở hộp khác.
    setOpened((current) => ({
      item,
      popup: 'download',
      fromDetail: current?.popup === 'detail' && current.item.id === item.id,
    }))
  }

  const popupProps = (popup: Popup) => ({
    open: opened?.popup === popup,
    onOpenChange: (open: boolean) => {
      if (!open) close()
    },
  })

  const item = opened?.item
  const dialogs = (
    <>
      {item && (
        <>
          <ScanDetailDialog
            {...popupProps('detail')}
            name={item.name}
            time={formatTimeLong(item.createdAt)}
            state={item.state === 'waiting' ? 'scanning' : item.state}
            downloading={zip.downloading}
            onDelete={() => remove(item)}
            onShare={() => share(item)}
            onDownload={() => void download(item)}
            onViewResult={() => onView(item)}
            onRescan={() => {
              setOpened(undefined)
              onRescan(item)
            }}
          />
          <ShareDialog
            {...popupProps('share')}
            name={item.name}
            url={shareUrl(item.id)}
            onCopy={() => void copy(shareUrl(item.id)).then(close)}
          />
          <ConfirmDialog
            {...popupProps('delete')}
            title="Xóa lượt quét này?"
            description={`${item.name} sẽ bị xóa khỏi lịch sử trên trình duyệt này. Người có liên kết vẫn xem được kết quả. Không thể hoàn tác.`}
            confirmLabel="Xóa lượt quét"
            onConfirm={() => {
              setOpened(undefined)
              onRemove(item)
            }}
          />
          <NoticeDialog {...popupProps('download')} title="Chưa tải được tệp ZIP">
            {zip.failure}
          </NoticeDialog>
          {(Object.keys(notices) as (keyof typeof notices)[]).map((key) => (
            <NoticeDialog key={key} {...popupProps(key)} title={notices[key].title}>
              {notices[key].text}
            </NoticeDialog>
          ))}
        </>
      )}
      <Toast
        open={copied}
        onOpenChange={setCopied}
        message="Đã sao chép liên kết chia sẻ vào bộ nhớ tạm."
      />
    </>
  )

  return { dialogs, open: (entry: ScanEntry) => show(entry, 'detail'), share, remove }
}
