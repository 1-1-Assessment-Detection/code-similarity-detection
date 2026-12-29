import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './Histogram.module.css'

type Tone = 'muted' | 'review' | 'high' | 'critical' | 'primary'

export type Bin = {
  /** Khoảng giá trị, đọc và hiện khi rê chuột, ví dụ "Từ 10% đến dưới 20%". */
  title: string
  count: number
  tone: Tone
  /** Nhãn dưới cột. Bỏ trống khi dùng `edges`. */
  label?: string
  /** Chữ trên đầu cột. */
  tag?: string
}

type Band = { label: string; from: number; to: number; tone: Tone }

type HistogramProps = {
  label: string
  bins: Bin[]
  /** Số vạch chia nhiều nhất trên trục dọc, không tính vạch 0. */
  maxTicks?: number
  /** Nhãn đặt tại mép giữa các cột, chia đều từ trái sang phải. */
  edges?: string[]
  /** Dải màu dưới trục, tính theo phần trăm bề ngang. */
  bands?: Band[]
  /** Vạch đứt dọc, tính theo phần trăm bề ngang. */
  marker?: { at: number; label: string }
  footer?: ReactNode
  tall?: boolean
}

function niceStep(max: number, ticks: number) {
  for (let scale = 1; ; scale *= 10) {
    for (const base of [1, 2, 3, 5]) if (base * scale * ticks >= max) return base * scale
  }
}

export function Histogram({
  label,
  bins,
  maxTicks = 4,
  edges,
  bands,
  marker,
  footer,
  tall,
}: HistogramProps) {
  const highest = Math.max(1, ...bins.map((bin) => bin.count))
  const step = niceStep(highest, maxTicks)
  const top = Math.ceil(highest / step) * step
  const ticks = Array.from({ length: top / step + 1 }, (_, index) => index * step)
  const percent = (value: number) => `${(value / top) * 100}%`

  return (
    <figure className={styles.figure} aria-label={label}>
      <p className={styles.axisName}>Số bài</p>
      <div className={cx(styles.chart, tall && styles.tall)}>
        <div className={styles.plot}>
          {ticks.map((tick) => (
            <div key={tick} className={styles.tick} style={{ bottom: percent(tick) }} aria-hidden>
              <span>{tick}</span>
            </div>
          ))}
          <ul className={styles.bars}>
            {bins.map((bin) => (
              <li key={bin.title} title={`${bin.title}: ${bin.count} bài`}>
                <span className="visually-hidden">
                  {bin.title}: {bin.count} bài
                </span>
                {bin.count > 0 && (
                  <div
                    className={cx(styles.bar, styles[bin.tone])}
                    style={{ height: percent(bin.count) }}
                    aria-hidden
                  >
                    {bin.tag && <span className={styles.tag}>{bin.tag}</span>}
                  </div>
                )}
              </li>
            ))}
          </ul>
          {marker && (
            <div
              className={cx(styles.marker, marker.at < 20 && styles.markerRight)}
              style={{ left: `${marker.at}%` }}
              aria-hidden
            >
              <span>{marker.label}</span>
            </div>
          )}
        </div>
        <div className={cx(styles.labels, edges && styles.edges)} aria-hidden>
          {edges
            ? edges.map((edge, index) => (
                <span key={edge} style={{ left: `${(index / (edges.length - 1)) * 100}%` }}>
                  {edge}
                </span>
              ))
            : bins.map((bin) => <span key={bin.title}>{bin.label}</span>)}
        </div>
        {bands && (
          <div className={styles.bands} aria-hidden>
            {bands.map(({ label: name, from, to, tone }) =>
              to > from ? (
                <div key={name} style={{ left: `${from}%`, width: `${to - from}%` }}>
                  <span className={cx(styles.band, styles[tone])} />
                  {to - from >= 10 && <span className={styles.bandName}>{name}</span>}
                </div>
              ) : null,
            )}
          </div>
        )}
      </div>
      {footer && <figcaption className={styles.footer}>{footer}</figcaption>}
    </figure>
  )
}
