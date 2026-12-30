const timeZone = 'Asia/Ho_Chi_Minh'

const parts = new Intl.DateTimeFormat('en-GB', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hourCycle: 'h23',
  timeZone,
})

function split(iso: string) {
  const values = Object.fromEntries(
    parts.formatToParts(new Date(iso)).map(({ type, value }) => [type, value]),
  )
  return {
    time: `${values.hour}:${values.minute}`,
    seconds: values.second,
    dayMonth: `${values.day}/${values.month}`,
    year: values.year,
  }
}

/** "18/12/2026", theo giờ Việt Nam như mọi hàm bên dưới. */
export function formatDate(iso: string) {
  const { dayMonth, year } = split(iso)
  return `${dayMonth}/${year}`
}

/** "12:18" */
export const formatTime = (iso: string) => split(iso).time

/** "11:52:07" */
export function formatClock(iso: string) {
  const { time, seconds } = split(iso)
  return `${time}:${seconds}`
}

/** "16:53 29/12" */
export function formatShortDateTime(iso: string) {
  const { time, dayMonth } = split(iso)
  return `${time} ${dayMonth}`
}

/** "16:53 29/12/2026" */
export const formatDateTime = (iso: string) => `${formatTime(iso)} ${formatDate(iso)}`

/** 0.36 -> "0,36". Bỏ trống `digits` thì chỉ hiện phần lẻ khi có. */
export const formatNumber = (value: number, digits?: number) =>
  value.toLocaleString('vi-VN', {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits ?? 2,
  })

/** 612 -> "612 MB", 1884 -> "1,84 GB". */
export const formatMemory = (mb: number) =>
  mb < 1024 ? `${formatNumber(mb, 0)} MB` : `${formatNumber(mb / 1024)} GB`

/** Bỏ dấu và viết thường, để tìm "tran" cũng ra "Trần". */
export const foldText = (text: string) =>
  text.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase()
