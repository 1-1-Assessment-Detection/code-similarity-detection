import { createContext, useContext } from 'react'

export const CopyContext = createContext<(text: string) => void>(() => undefined)

/** Trả về hàm sao chép chữ vào bộ nhớ tạm rồi báo "Đã sao chép". */
export const useCopy = () => useContext(CopyContext)
