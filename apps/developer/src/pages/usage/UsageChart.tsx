import { useState, type CSSProperties } from 'react'
import { cx } from '../../lib/cx'
import styles from './UsageChart.module.css'

export type ChartSeries = { id: string; name: string; color: string }
export type ChartColumn = {
  id: string
  label: string
  /** Mã chuỗi -> số yêu cầu. */
  requests: Record<string, number>
}

type UsageChartProps = {
  /** Tên bảng dành cho trình đọc màn hình. */
  caption: string
  /** Tiêu đề cột mốc thời gian, ví dụ "Giờ". */
  timeHeader: string
  series: ChartSeries[]
  columns: ChartColumn[]
}

/** Cột nằm ở nửa phải thì chú thích chuyển sang bên trái để không tràn ra ngoài. */
const flipFrom = 0.5
/** Nhiều cột hơn mức này thì chỉ ghi nhãn vài mốc cách đều. */
const maxLabels = 7
const spacedLabels = 4

const plain = new Intl.NumberFormat('vi-VN')
const compact = new Intl.NumberFormat('vi-VN', { notation: 'compact' })
const formatTick = (value: number) => (value < 10_000 ? plain : compact).format(value)

/** Đỉnh trục tròn số, chia đôi vẫn là số nguyên: 2, 4, 6, 8, 10, 20, 40... */
function axisMax(peak: number) {
  let unit = 1
  while (unit * 10 < peak) unit *= 10
  return unit * ([2, 4, 6, 8].find((step) => unit * step >= peak) ?? 10)
}

function labelledColumns(count: number) {
  if (count <= maxLabels) return Array.from({ length: count }, (_, index) => index)
  return Array.from({ length: spacedLabels }, (_, index) =>
    Math.round((index * (count - 1)) / (spacedLabels - 1)),
  )
}

export function UsageChart({ caption, timeHeader, series, columns }: UsageChartProps) {
  const [hovered, setHovered] = useState<string>()

  const bars = columns.map((column, index) => {
    const parts = series
      .map((item) => ({ ...item, value: column.requests[item.id] ?? 0 }))
      .filter(({ value }) => value > 0)
    return {
      ...column,
      /** Giữa cột nằm ở đâu trên trục ngang, từ 0 tới 1. */
      position: (index + 0.5) / columns.length,
      parts,
      total: parts.reduce((total, { value }) => total + value, 0),
    }
  })
  const max = axisMax(Math.max(0, ...bars.map(({ total }) => total)))
  const labelled = labelledColumns(columns.length)
  const percent = (value: number) => `${(value / max) * 100}%`

  return (
    <>
      <div className={styles.plot} aria-hidden>
        {[0, max / 2, max].map((tick) => (
          <div key={tick} className={styles.tick} style={{ bottom: percent(tick) }}>
            {formatTick(tick)}
          </div>
        ))}
        <div className={styles.bands}>
          {bars.map(({ id, label, position, parts, total }, index) => (
            <div
              key={id}
              className={styles.band}
              onPointerEnter={() => setHovered(id)}
              onPointerLeave={() => setHovered(undefined)}
            >
              {total > 0 && (
                <div className={styles.stack} style={{ height: percent(total) }}>
                  {parts.map((part) => (
                    <div
                      key={part.id}
                      className={styles.bar}
                      style={{
                        height: `${(part.value / total) * 100}%`,
                        backgroundColor: part.color,
                      }}
                    />
                  ))}
                </div>
              )}
              {labelled.includes(index) && <span className={styles.hour}>{label}</span>}
              {total > 0 && hovered === id && (
                <div
                  className={cx(styles.tooltip, position > flipFrom && styles.flipped)}
                  style={{ '--position': position } as CSSProperties}
                >
                  <p className={styles.tooltipTitle}>
                    {label}, {plain.format(total)} yêu cầu
                  </p>
                  {parts.map((part) => (
                    <div key={part.id} className={styles.tooltipRow}>
                      <Swatch color={part.color} />
                      <span className={styles.tooltipName}>{part.name}</span>
                      <span className={styles.tooltipValue}>{plain.format(part.value)}</span>
                    </div>
                  ))}
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      <ul className={styles.legend}>
        {series.map(({ id, name, color }) => (
          <li key={id} className={styles.legendItem}>
            <Swatch color={color} />
            {name}
          </li>
        ))}
      </ul>

      {/* Trình đọc màn hình đọc bảng này thay cho hình cột. Phải ẩn bằng khung bọc ngoài, vì bảng
          luôn nở theo nội dung, tự ẩn thì vẫn kéo trang rộng ra. */}
      <div className="visually-hidden">
        <table>
          <caption>{caption}</caption>
          <thead>
            <tr>
              <th scope="col">{timeHeader}</th>
              {series.map(({ id, name }) => (
                <th key={id} scope="col">
                  {name}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {bars
              .filter(({ total }) => total > 0)
              .map(({ id, label, requests }) => (
                <tr key={id}>
                  <th scope="row">{label}</th>
                  {series.map((item) => (
                    <td key={item.id}>{requests[item.id] ?? 0}</td>
                  ))}
                </tr>
              ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function Swatch({ color }: { color: string }) {
  return <span className={styles.swatch} style={{ backgroundColor: color }} />
}
