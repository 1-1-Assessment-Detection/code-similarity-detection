import { useEffect, useEffectEvent } from 'react'

/** Nhắn giữa các cửa sổ đang mở trang này trong cùng trình duyệt. Cửa sổ gửi không tự nhận lại tin của mình. */
const channel = new BroadcastChannel('csd-web')

/** Báo cho các cửa sổ khác: vừa đăng nhập hoặc đăng xuất. */
export const tellSessionChanged = () => channel.postMessage('session')

/** Chạy khi một cửa sổ khác vừa đăng nhập hoặc đăng xuất. */
export function useSessionChanged(onChange: () => void) {
  const handle = useEffectEvent(onChange)
  useEffect(() => {
    const listener = () => handle()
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
