import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { useToast } from '../../lib/toast'
import { useAdminData } from '../../mocks/data'

export function RestartContainerDialog({ name, onClose }: { name: string; onClose: () => void }) {
  const { restartContainer } = useAdminData()
  const showToast = useToast()

  return (
    <ConfirmDialog
      icon="rotate-ccw"
      title={`Khởi động lại ${name}?`}
      description={
        name === 'api'
          ? 'API ngừng trả lời trong lúc khởi động lại. Lượt quét gửi qua API đang dở sẽ tự chạy tiếp sau đó.'
          : 'Container ngừng hoạt động trong lúc khởi động lại.'
      }
      confirmLabel="Khởi động lại"
      onConfirm={() => {
        restartContainer(name)
        showToast(`Đã gửi lệnh khởi động lại ${name}.`)
      }}
      onClose={onClose}
    />
  )
}
