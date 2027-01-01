import { useState } from 'react'
import { ConfirmDialog } from '../../components/ui/ConfirmDialog'
import { RadioList } from '../../components/ui/RadioList'
import { useToast } from '../../lib/toast'
import type { Service } from '../../lib/types'

type Mode = 'latest' | 'current'

type RedeployDialogProps = {
  service: Service
  /** Commit của bản đang chạy, không có khi chạy từ image. */
  commit: string | null
  onClose: () => void
}

export function RedeployDialog({ service, commit, onClose }: RedeployDialogProps) {
  const [mode, setMode] = useState<Mode>('latest')
  const showToast = useToast()
  const { name, source } = service

  const options: { value: Mode; label: string; description: string }[] =
    source.type === 'repo'
      ? [
          {
            value: 'latest',
            label: `Lấy commit mới nhất trên ${source.branch}`,
            description: 'Build lại từ mã nguồn rồi thay bản đang chạy.',
          },
          {
            value: 'current',
            label: 'Dùng lại bản đang chạy',
            description: `Không build lại, chỉ tạo lần deploy mới từ bản ${commit}.`,
          },
        ]
      : [
          {
            value: 'latest',
            label: 'Lấy image mới nhất',
            description: `Tải lại ${source.image} rồi thay bản đang chạy.`,
          },
          {
            value: 'current',
            label: 'Dùng lại bản đang chạy',
            description: 'Không tải lại, chỉ tạo lần deploy mới từ image đang dùng.',
          },
        ]

  return (
    <ConfirmDialog
      icon="upload"
      title={`Deploy lại ${name}?`}
      description="Trang hiện tại vẫn chạy cho đến khi bản mới sẵn sàng."
      confirmLabel="Deploy lại"
      onConfirm={() => showToast(`Đã gửi lệnh deploy lại ${name}.`)}
      onClose={onClose}
    >
      <RadioList label="Cách deploy" options={options} value={mode} onValueChange={setMode} />
    </ConfirmDialog>
  )
}
