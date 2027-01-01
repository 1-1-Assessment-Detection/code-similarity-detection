import { createContext, useContext } from 'react'

export const ToastContext = createContext<(message: string) => void>(() => undefined)

/** Trả về hàm hiện thông báo thành công ở cuối trang. */
export const useToast = () => useContext(ToastContext)
