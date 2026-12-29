import { useState } from 'react'
import { ShareDialog } from '../../components/blocks/ScanDialogs'
import { NoticeDialog } from '../../components/ui/NoticeDialog'
import { Toast } from '../../components/ui/Toast'
import { NO_RESPONSE } from '../../lib/api'
import { scansApi } from '../../lib/scans'
import { useSession } from '../../lib/session'
import { shareUrl, useCopyLink } from '../../lib/shareLink'

type Popup = 'share' | 'private' | 'offline' | 'download'

const notices = {
  private: {
    title: 'Chưa chia sẻ được báo cáo',
    text: 'Lượt quét này lưu trong tài khoản nên chỉ mình bạn xem được. Máy chủ chưa hỗ trợ mở quyền xem cho người khác.',
  },
  offline: { title: 'Chưa kiểm tra được quyền xem', text: NO_RESPONSE },
  download: {
    title: 'Chưa tải lại được tệp ZIP',
    text: 'Máy chủ chưa hỗ trợ tải lại tệp bài nộp đã gửi.',
  },
}

/** Nút chia sẻ và tải ZIP của trang kết quả. */
export function useReportSharing(scanId: string, name: string) {
  const { user } = useSession()
  const [popup, setPopup] = useState<Popup>()
  const { copied, setCopied, copy } = useCopyLink()
  const popupProps = (key: Popup) => ({
    open: popup === key,
    onOpenChange: (open: boolean) => setPopup(open ? key : undefined),
  })

  async function share() {
    // Khách mở được trang này thì ai có liên kết cũng mở được. Người đăng nhập thì phải kiểm tra.
    if (!user) return setPopup('share')
    try {
      setPopup((await scansApi.isPublic(scanId)) ? 'share' : 'private')
    } catch {
      setPopup('offline')
    }
  }

  const url = shareUrl(scanId)
  const dialogs = (
    <>
      <ShareDialog
        {...popupProps('share')}
        name={name}
        url={url}
        onCopy={() => void copy(url).then(() => setPopup(undefined))}
      />
      {(Object.keys(notices) as (keyof typeof notices)[]).map((key) => (
        <NoticeDialog key={key} {...popupProps(key)} title={notices[key].title}>
          {notices[key].text}
        </NoticeDialog>
      ))}
      <Toast
        open={copied}
        onOpenChange={setCopied}
        message="Đã sao chép liên kết chia sẻ vào bộ nhớ tạm."
      />
    </>
  )

  return { dialogs, share: () => void share(), download: () => setPopup('download') }
}
