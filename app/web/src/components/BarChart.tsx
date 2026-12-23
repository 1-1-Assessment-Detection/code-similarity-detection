import { useEffect, useRef, useState } from 'react'
import { formatNumber } from '../format.ts'

export interface Series { id: string; name: string; color: string }
export interface Column { label: string; tip: string; values: Record<string, number> }

const HEIGHT = 240
const AXIS_W = 34       // chỗ cho số trục y
const TOP = 10
const BASE = 210        // đường 0
const GAP = 2           // khe giữa các đoạn cột chồng

// Trục y đẹp: 0 / giữa / max, max là 2 lần một bước tròn (1, 2, 2.5, 5 × 10^n)
function niceMax(v: number): number {
  if (v <= 2) return 2
  const half = v / 2
  const mag = 10 ** Math.floor(Math.log10(half))
  const step = [1, 2, 2.5, 5, 10].map(m => m * mag).find(s => s >= half && Number.isInteger(s)) ?? 10 * mag
  return step * 2
}

// Cột chồng SVG thuần (Figma 01 · Vùng vẽ). Rê chuột vào cột để xem số.
export function BarChart({ columns, series }: { columns: Column[]; series: Series[] }) {
  const box = useRef<HTMLDivElement>(null)
  const [width, setWidth] = useState(900)
  const [hover, setHover] = useState<number | null>(null)

  useEffect(() => {
    const el = box.current
    if (!el) return
    const ro = new ResizeObserver(([e]) => setWidth(Math.max(280, e.contentRect.width)))
    ro.observe(el)
    return () => ro.disconnect()
  }, [])

  const totals = columns.map(c => series.reduce((s, x) => s + (c.values[x.id] ?? 0), 0))
  const max = niceMax(Math.max(0, ...totals))
  const plotW = width - AXIS_W
  const slot = plotW / Math.max(1, columns.length)
  const barW = Math.max(4, Math.min(22, slot * 0.6))
  const y = (v: number) => BASE - (v / max) * (BASE - TOP)
  const n = columns.length
  const labelAt = new Set([0, Math.round((n - 1) / 3), Math.round((2 * (n - 1)) / 3), n - 1])

  return (
    <div className="chart" ref={box} onMouseLeave={() => setHover(null)}>
      <svg width={width} height={HEIGHT} role="img" aria-label="Biểu đồ số yêu cầu API">
        {[max, max / 2, 0].map(v => (
          <g key={v}>
            <rect x={AXIS_W} y={y(v)} width={plotW} height={1} fill="var(--border-divider)" />
            <text x={0} y={y(v) + 4} className="chart-tick">{formatNumber(v)}</text>
          </g>
        ))}
        {columns.map((c, i) => {
          const x = AXIS_W + i * slot + (slot - barW) / 2
          let top = BASE
          const parts = series.filter(s => (c.values[s.id] ?? 0) > 0)
          return (
            <g key={i}>
              {parts.map((s, j) => {
                const h = Math.max(1, BASE - y(c.values[s.id]) - (j > 0 ? GAP : 0))
                top -= h + (j > 0 ? GAP : 0)
                const last = j === parts.length - 1
                return last
                  ? <path key={s.id} d={roundTop(x, top, barW, h)} fill={s.color} />
                  : <rect key={s.id} x={x} y={top} width={barW} height={h} fill={s.color} />
              })}
              {labelAt.has(i) && (
                <text x={i === 0 ? AXIS_W : i === n - 1 ? width : AXIS_W + i * slot + slot / 2} y={BASE + 24}
                  textAnchor={i === 0 ? 'start' : i === n - 1 ? 'end' : 'middle'} className="chart-tick">{c.label}</text>
              )}
              {/* vùng rê chuột rộng hơn cột */}
              <rect x={AXIS_W + i * slot} y={TOP} width={slot} height={BASE - TOP} fill="transparent"
                onMouseEnter={() => setHover(i)} />
            </g>
          )
        })}
      </svg>
      {totals.every(t => t === 0) && <p className="chart-empty">Chưa có yêu cầu nào trong khoảng này.</p>}
      {hover !== null && totals[hover] > 0 && (
        <div className="chart-tip" style={{ left: Math.min(width - 190, AXIS_W + hover * slot + slot / 2 + 12) }}>
          <strong>{columns[hover].tip}</strong>
          {series.filter(s => (columns[hover].values[s.id] ?? 0) > 0).map(s => (
            <div key={s.id} className="chart-tip-row">
              <i style={{ background: s.color }} /><span>{s.name}</span><b>{formatNumber(columns[hover].values[s.id])}</b>
            </div>
          ))}
          <div className="chart-tip-row total"><span>Tổng</span><b>{formatNumber(totals[hover])}</b></div>
        </div>
      )}
    </div>
  )
}

// Đầu cột bo 4px, chân cột thẳng trên đường 0
function roundTop(x: number, y: number, w: number, h: number) {
  const r = Math.min(4, w / 2, h)
  return `M${x},${y + h}V${y + r}Q${x},${y} ${x + r},${y}H${x + w - r}Q${x + w},${y} ${x + w},${y + r}V${y + h}Z`
}
