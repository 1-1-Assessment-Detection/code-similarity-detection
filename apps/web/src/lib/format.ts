const time = new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})
const date = new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh',
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
})
const size = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 })

/** 09:42 27/12/2026 */
export function formatTime(iso: string) {
  const value = new Date(iso)
  return `${time.format(value)} ${date.format(value)}`
}

/** 27/12/2026 lúc 09:42 (GMT+7) */
export function formatTimeLong(iso: string) {
  const value = new Date(iso)
  return `${date.format(value)} lúc ${time.format(value)} (GMT+7)`
}

export function formatSize(bytes: number) {
  const megabytes = bytes / 1024 / 1024
  return megabytes < 0.1 ? `${size.format(bytes / 1024)} KB` : `${size.format(megabytes)} MB`
}

const percent = new Intl.NumberFormat('vi-VN', {
  style: 'percent',
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
})

/** Nhận số từ 0 đến 100, ví dụ 91.2 thành "91,2%". */
export const formatPercent = (value: number) => percent.format(value / 100)

const integer = new Intl.NumberFormat('vi-VN')
export const formatCount = (value: number) => integer.format(value)
