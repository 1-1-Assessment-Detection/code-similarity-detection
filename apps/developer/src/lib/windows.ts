import { useEffect, useEffectEvent } from 'react'

/** Nhắn giữa các cửa sổ đang mở trang này trong cùng trình duyệt. Cửa sổ gửi không tự nhận lại tin của mình. */
const channel = new BroadcastChannel('csd-developer')

/** "session" = vừa đăng nhập hoặc đăng xuất, "keys" = vừa tạo, đổi tên hoặc thu hồi khóa. */
type Topic = 'session' | 'keys'

export const tellOtherWindows = (topic: Topic) => channel.postMessage(topic)

/** Chạy khi một cửa sổ khác báo tin. */
export function useOtherWindows(topic: Topic, onNews: () => void) {
  const handle = useEffectEvent((event: MessageEvent) => {
    if (event.data === topic) onNews()
  })
  useEffect(() => {
    const listener = (event: MessageEvent) => handle(event)
    channel.addEventListener('message', listener)
    return () => channel.removeEventListener('message', listener)
  }, [])
}

/** Chạy mỗi khi người dùng quay lại cửa sổ này. */
export function useWindowReturn(onReturn: () => void) {
  const handle = useEffectEvent(onReturn)
  useEffect(() => {
    const listener = () => handle()
    window.addEventListener('focus', listener)
    return () => window.removeEventListener('focus', listener)
  }, [])
}
