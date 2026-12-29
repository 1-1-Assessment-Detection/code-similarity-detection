import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { formatPercent } from '../../lib/format'
import { levelOf, type Cluster, type Submission } from '../../lib/report'
import { Icon } from '../ui/Icon'
import styles from './ClusterGraph.module.css'

type Point = { x: number; y: number }
type Placed = { submission: Submission; home: Point; phase: number }
type Group = { key: string; cluster?: Cluster; nodes: Placed[] }

const WIDTH = 720
const COMPACT = { width: 360, height: 232 }
const DRIFT = 5
const FRAME = 1000 / 30
// Nhiều bài thì mặc định đứng yên cho nhẹ máy.
const MAX_MOVING = 120
// Chữ dài hơn mức này không vừa vòng tròn, nên đặt xuống dưới.
const MAX_INSIDE = 6

/** Mỗi nhóm là một vòng tròn, các vòng xếp thành hàng từ trái sang phải. */
function place(clusters: Cluster[], singles: Submission[], width: number, minHeight: number, radius: number) {
  const cells = [
    ...clusters.map((cluster) => {
      const count = cluster.members.length
      const ring = count === 2 ? 74 : Math.max(radius * 3.6, (count * radius * 3) / (2 * Math.PI))
      const size = ring + radius + 24
      return {
        cluster,
        members: cluster.members,
        ring,
        w: size * 2,
        // Nhóm hai bài chỉ là một đoạn gần nằm ngang.
        h: count === 2 ? radius * 2 + 84 : size * 2,
      }
    }),
    ...singles.map((single) => ({
      cluster: undefined,
      members: [single],
      ring: 0,
      w: radius * 2 + 40,
      h: radius * 2 + 44,
    })),
  ]
  const fullWidth = Math.max(width, ...cells.map((cell) => cell.w))

  const rows: (typeof cells)[] = []
  let used = Infinity
  for (const cell of cells) {
    if (used + cell.w > fullWidth) {
      rows.push([])
      used = 0
    }
    rows.at(-1)?.push(cell)
    used += cell.w
  }

  const heights = rows.map((row) => Math.max(...row.map((cell) => cell.h)))
  const needed = heights.reduce((total, height) => total + height, 0)
  const height = Math.max(minHeight, needed)
  const spareY = (height - needed) / (rows.length + 1)

  const groups: Group[] = []
  let y = spareY
  rows.forEach((row, rowIndex) => {
    const rowHeight = heights[rowIndex] ?? 0
    const spareX = (fullWidth - row.reduce((total, cell) => total + cell.w, 0)) / (row.length + 1)
    let x = spareX
    for (const cell of row) {
      const center = { x: x + cell.w / 2, y: y + rowHeight / 2 }
      const count = cell.members.length
      const start = count === 2 ? Math.PI * 1.08 : -Math.PI * 0.78
      groups.push({
        key: cell.members.map((member) => member.number).join('-'),
        cluster: cell.cluster,
        nodes: cell.members.map((submission, index) => {
          const angle = start + (index / count) * 2 * Math.PI
          return {
            submission,
            phase: submission.number * 1.7,
            home: {
              x: center.x + cell.ring * Math.cos(angle),
              y: center.y + cell.ring * Math.sin(angle),
            },
          }
        }),
      })
      x += cell.w + spareX
    }
    y += rowHeight + spareY
  })
  return { groups, width: fullWidth, height }
}

/** Thời gian đã chạy, tính bằng giây. Dừng thì giữ nguyên vị trí. */
function useClock(running: boolean) {
  const [time, setTime] = useState(0)
  useEffect(() => {
    if (!running) return
    let last = performance.now()
    let frame = requestAnimationFrame(function tick(now) {
      if (now - last >= FRAME) {
        const passed = Math.min(now - last, 100)
        last = now
        setTime((value) => value + passed / 1000)
      }
      frame = requestAnimationFrame(tick)
    })
    return () => cancelAnimationFrame(frame)
  }, [running])
  return time
}

type ClusterGraphProps = {
  clusters: Cluster[]
  threshold: number
  label: (name: string) => string
  /** Số thứ tự của các bài đang làm nổi. */
  selected?: Set<number>
  onSelect?: (submission: Submission) => void
  /** Bài không thuộc nhóm nào. */
  singles?: Submission[]
  /** Sơ đồ nhỏ của một nhóm. */
  compact?: boolean
  /** Phần điều khiển thêm, nằm cạnh nút tạm dừng. */
  controls?: ReactNode
  legend?: ReactNode
}

export function ClusterGraph({
  clusters,
  threshold,
  label,
  selected,
  onSelect,
  singles = [],
  compact = false,
  controls,
  legend,
}: ClusterGraphProps) {
  const radius = compact ? 22 : 26
  const size = compact ? COMPACT : { width: WIDTH, height: 660 }
  const count = clusters.reduce((total, item) => total + item.members.length, singles.length)
  const [moving, setMoving] = useState(
    () => count <= MAX_MOVING && !window.matchMedia('(prefers-reduced-motion: reduce)').matches,
  )
  const time = useClock(moving)
  const { groups, width, height } = useMemo(
    () => place(clusters, singles, size.width, size.height, radius),
    [clusters, singles, size.width, size.height, radius],
  )

  const positionOf = ({ home, phase }: Placed): Point => ({
    x: home.x + DRIFT * Math.sin(time * 0.7 + phase),
    y: home.y + DRIFT * Math.cos(time * 0.55 + phase * 1.3),
  })

  return (
    <div className={cx(styles.graph, compact && styles.compact)}>
      <div className={styles.canvas}>
        <svg
          viewBox={`0 0 ${width} ${height}`}
          role="group"
          aria-label="Sơ đồ các bài giống nhau"
          className={styles.svg}
        >
          {groups.map(({ key, cluster, nodes }) => {
            const points = new Map(nodes.map((node) => [node.submission.number, positionOf(node)]))
            const showScores =
              nodes.length <= 4 ||
              (nodes.length <= 8 && nodes.some((node) => selected?.has(node.submission.number)))
            return (
              <g key={key}>
                {cluster && (
                  <polygon
                    points={[...points.values()].map(({ x, y }) => `${x},${y}`).join(' ')}
                    className={styles.hull}
                    strokeWidth={radius * 2 + (compact ? 20 : 16)}
                  />
                )}
                {cluster?.pairs.map((pair) => {
                  const from = points.get(pair.a.number)
                  const to = points.get(pair.b.number)
                  if (!from || !to) return null
                  const score = formatPercent(pair.similarity)
                  const labelWidth = score.length * 7.4 + 8
                  return (
                    <g key={`${pair.a.number}-${pair.b.number}`}>
                      <title>{`${label(pair.a.name)} và ${label(pair.b.name)}: ${score}`}</title>
                      <line
                        x1={from.x}
                        y1={from.y}
                        x2={to.x}
                        y2={to.y}
                        className={styles[levelOf(pair.similarity, threshold)]}
                      />
                      {showScores && (
                        <g transform={`translate(${(from.x + to.x) / 2} ${(from.y + to.y) / 2})`}>
                          <rect
                            x={-labelWidth / 2}
                            y={-9}
                            width={labelWidth}
                            height={18}
                            className={styles.scoreBox}
                          />
                          <text className={styles.score}>{score}</text>
                        </g>
                      )}
                    </g>
                  )
                })}
                {nodes.map(({ submission }) => {
                  const point = points.get(submission.number)
                  if (!point) return null
                  const text = label(submission.name)
                  const isSelected = selected?.has(submission.number)
                  const outside = text.length > MAX_INSIDE
                  const select = onSelect && (() => onSelect(submission))
                  return (
                    <g
                      key={submission.number}
                      transform={`translate(${point.x} ${point.y})`}
                      className={cx(
                        styles.node,
                        isSelected && styles.selected,
                        outside && styles.outside,
                      )}
                      {...(select && {
                        role: 'button',
                        tabIndex: 0,
                        'aria-label': text,
                        'aria-pressed': Boolean(isSelected),
                        onClick: select,
                        onKeyDown: (event) => {
                          if (event.key !== 'Enter' && event.key !== ' ') return
                          event.preventDefault()
                          select()
                        },
                      })}
                    >
                      <circle r={radius} />
                      <text y={outside ? radius + 12 : 0}>{text}</text>
                    </g>
                  )
                })}
              </g>
            )
          })}
        </svg>
      </div>
      {legend}
      <div className={styles.controls}>
        <button type="button" className={styles.pause} onClick={() => setMoving(!moving)}>
          {moving && <Icon name="pause" size={16} />}
          {moving ? 'Tạm dừng' : 'Chuyển động'}
        </button>
        {controls}
      </div>
    </div>
  )
}
