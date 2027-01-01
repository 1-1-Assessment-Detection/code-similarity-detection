export type TimeRange = '15m' | '1h' | '24h'

const minutes: Record<TimeRange, number> = { '15m': 15, '1h': 60, '24h': 24 * 60 }

export const timeRangeOptions: { value: TimeRange; label: string }[] = [
  { value: '15m', label: '15 phút qua' },
  { value: '1h', label: '1 giờ qua' },
  { value: '24h', label: '24 giờ qua' },
]

export const timeRangeLabel = (range: TimeRange) =>
  timeRangeOptions.find((option) => option.value === range)?.label ?? ''

export const isWithin = (at: string, range: TimeRange, now: string) =>
  Date.parse(at) >= Date.parse(now) - minutes[range] * 60_000
