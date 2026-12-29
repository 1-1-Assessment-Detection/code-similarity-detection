import { MessagePanel } from '../../components/blocks/MessagePanel'
import { ButtonLink } from '../../components/ui/Button'

/** Địa chỉ trỏ tới bài hoặc cluster không có trong lượt quét. */
export function NotInReport({ title, to, action }: { title: string; to: string; action: string }) {
  return (
    <MessagePanel
      title={title}
      action={
        <ButtonLink to={to} variant="secondary">
          {action}
        </ButtonLink>
      }
    >
      Liên kết không đúng, hoặc ngưỡng giống nhau đã thay đổi.
    </MessagePanel>
  )
}
