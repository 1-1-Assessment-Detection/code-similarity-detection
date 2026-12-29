import { useState } from 'react'
import { cx } from '../../lib/cx'
import type { UsageHour, UsageSeries } from '../../mock/usage'
import styles from './UsageChart.module.css'

type UsageChartProps = {
  series: UsageSeries[]
  hours: UsageHour[]
}

const max = 40
const ticks = [0, 20, 40]
const hourLabels = [0, 8, 15, 23]
/** Từ giờ này trở đi, chú thích nằm bên trái cột để không tràn ra ngoài. */
const flipFrom = 18

const colors = ['var(--color-chart-1)', 'var(--color-chart-2)']
const clock = (hour: number) => `${String(hour).padStart(2, '0')}:00`
const sum = (values: number[]) => values.reduce((total, value) => total + value, 0)
const percent = (value: number) => `${(value / max) * 100}%`

export function UsageChart({ series, hours }: UsageChartProps) {
  const [hovered, setHovered] = useState<number>()

  return (
    <>
      <div className={styles.plot} aria-hidden>
        {ticks.map((tick) => (
          <div key={tick} className={styles.tick} style={{ bottom: percent(tick) }}>
            {tick}
          </div>
        ))}
        <div className={styles.bands}>
          {Array.from({ length: 24 }, (_, hour) => {
            const requests = hours.find((item) => item.hour === hour)?.requests
            return (
              <div
                key={hour}
                className={styles.band}
                onPointerEnter={() => setHovered(hour)}
                onPointerLeave={() => setHovered(undefined)}
              >
                {requests && (
                  <div className={styles.stack} style={{ height: percent(sum(requests)) }}>
                    {requests.map(
                      (value, index) =>
                        value > 0 && (
                          <div
                            key={series[index]?.id}
                            className={styles.bar}
                            style={{
                              height: `${(value / sum(requests)) * 100}%`,
                              backgroundColor: colors[index],
                            }}
                          />
                        ),
                    )}
                  </div>
                )}
                {hourLabels.includes(hour) && <span className={styles.hour}>{clock(hour)}</span>}
                {requests && hovered === hour && (
                  <div className={cx(styles.tooltip, hour >= flipFrom && styles.flipped)}>
                    <p className={styles.tooltipTitle}>
                      {clock(hour)}, {sum(requests)} yêu cầu
                    </p>
                    {series.map(
                      ({ id, name }, index) =>
                        Boolean(requests[index]) && (
                          <div key={id} className={styles.tooltipRow}>
                            <Swatch color={colors[index]} />
                            <span className={styles.tooltipName}>{name}</span>
                            <span className={styles.tooltipValue}>{requests[index]}</span>
                          </div>
                        ),
                    )}
                  </div>
                )}
              </div>
            )
          })}
        </div>
      </div>

      <ul className={styles.legend}>
        {series.map(({ id, name }, index) => (
          <li key={id} className={styles.legendItem}>
            <Swatch color={colors[index]} />
            {name}
          </li>
        ))}
      </ul>

      {/* Trình đọc màn hình đọc bảng này thay cho hình cột. */}
      <table className="visually-hidden">
        <caption>Yêu cầu API theo giờ và theo khóa</caption>
        <thead>
          <tr>
            <th scope="col">Giờ</th>
            {series.map(({ id, name }) => (
              <th key={id} scope="col">
                {name}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {hours.map(({ hour, requests }) => (
            <tr key={hour}>
              <th scope="row">{clock(hour)}</th>
              {series.map(({ id }, index) => (
                <td key={id}>{requests[index]}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}

function Swatch({ color }: { color?: string }) {
  return <span className={styles.swatch} style={{ backgroundColor: color }} />
}
