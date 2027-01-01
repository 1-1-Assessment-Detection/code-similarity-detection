import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { useToast } from '../../lib/toast'
import { useAdminData } from '../../mocks/data'

export function RestartServiceDialog({ name, onClose }: { name: string; onClose: () => void }) {
  const { restartService } = useAdminData()
  const showToast = useToast()

  return (
    <ConfirmDialog
      icon="rotate-ccw"
      title={`Khởi động lại ${name}?`}
      description="Service ngừng trả lời trong lúc khởi động lại. Bản đang chạy không thay đổi."
      confirmLabel="Khởi động lại"
      onConfirm={() => {
        restartService(name)
        showToast(`Đã gửi lệnh khởi động lại ${name}.`)
      }}
      onClose={onClose}
    />
  )
}
