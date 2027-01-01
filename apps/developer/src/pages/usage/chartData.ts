import { shortId } from '../../lib/format'
import type { ApiKey } from '../../lib/keys'
import type { Usage } from '../../lib/usage'
import type { ChartColumn, ChartSeries } from './UsageChart'

export type ChartMode = 'key' | 'endpoint'

/** Số màu --color-chart-* có trong tokens.css. */
const tokenColors = 8

/** Hết màu trong tokens thì xoay sắc độ theo góc vàng, nên bao nhiêu chuỗi cũng có màu riêng. */
const colorAt = (index: number) =>
  index < tokenColors
    ? `var(--color-chart-${index + 1})`
    : `oklch(55% 0.14 ${Math.round((index * 137.5) % 360)})`

/** Mã của nhóm số liệu gộp từ khóa cấu hình trên máy chủ, khớp LegacyId trong ApiKeys.cs. */
const legacyId = 'legacy'

/** Mã theo dõi của khóa. Khóa không thuộc tài khoản nào thì không có trong danh sách, dùng tạm id. */
export const keyCode = (id: string, allKeys: ApiKey[]) =>
  allKeys.find((key) => key.id === id)?.public_id ?? id

/** Hai khóa được phép trùng tên, nên nhãn luôn kèm mã theo dõi. */
export function keyLabel({ id, name, revoked }: Usage['keys'][number], allKeys: ApiKey[]) {
  const label = id === legacyId ? name : `${name} · ${shortId(keyCode(id, allKeys))}`
  return revoked ? `${label} (đã thu hồi)` : label
}

/**
 * Màu đi theo khóa: xếp theo mọi khóa của tài khoản, cũ nhất trước, nên đổi bộ lọc không làm khóa đổi màu.
 * Khóa không thuộc tài khoản nào (chỉ admin thấy) xếp sau cùng.
 */
function keySeries(usage: Usage, allKeys: ApiKey[]): ChartSeries[] {
  const order = allKeys.map(({ id }) => id).reverse()
  for (const { id } of usage.keys) if (!order.includes(id)) order.push(id)
  return usage.keys
    .map((key) => ({ id: key.id, name: keyLabel(key, allKeys), index: order.indexOf(key.id) }))
    .sort((a, b) => a.index - b.index)
    .map(({ id, name, index }) => ({ id, name, color: colorAt(index) }))
}

function endpointSeries(usage: Usage): ChartSeries[] {
  return usage.endpoints
    .map(({ endpoint }) => endpoint)
    .sort()
    .map((endpoint, index) => ({ id: endpoint, name: endpoint, color: colorAt(index) }))
}

export function chartOf(usage: Usage, allKeys: ApiKey[], mode: ChartMode) {
  const columns: ChartColumn[] = usage.series.map(({ start, by_key, by_endpoint }) => ({
    id: start,
    // Mốc đã là giờ Việt Nam: theo giờ -> "06:00", theo ngày -> "24/12".
    label: usage.bucket === 'hour' ? start.slice(11, 16) : `${start.slice(8, 10)}/${start.slice(5, 7)}`,
    requests: mode === 'key' ? by_key : by_endpoint,
  }))
  const series = mode === 'key' ? keySeries(usage, allKeys) : endpointSeries(usage)
  // Khóa chỉ có token mà không có yêu cầu nào trong khoảng này thì không có gì để vẽ.
  return { columns, series: series.filter(({ id }) => columns.some(({ requests }) => requests[id])) }
}
