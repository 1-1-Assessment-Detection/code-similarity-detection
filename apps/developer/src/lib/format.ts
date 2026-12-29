const date = new Intl.DateTimeFormat('vi-VN', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  timeZone: 'Asia/Ho_Chi_Minh',
})

/** "2026-12-18T03:00:00Z" -> "18/12/2026", theo giờ Việt Nam. */
export const formatDate = (iso: string) => date.format(new Date(iso))

/** Rút gọn mã dài: "59616426…f693". */
export const shortId = (id: string) => `${id.slice(0, 8)}…${id.slice(-4)}`
