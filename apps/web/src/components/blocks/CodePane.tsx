import { useRef, type ReactNode } from 'react'
import { cx } from '../../lib/cx'
import type { DiffRow } from '../../lib/diff'
import type { LineSpan } from '../../lib/report'
import { Bevel } from '../ui/Bevel'
import { CodeLine, DiffLine } from '../ui/Code'
import { IconButton } from '../ui/IconButton'
import styles from './CodePane.module.css'

type FrameProps = {
  title: string
  subtitle?: ReactNode
  actions?: ReactNode
  children: ReactNode
}

function Frame({ title, subtitle, actions, children }: FrameProps) {
  return (
    <Bevel tone="code" className={styles.pane}>
      <header className={styles.header}>
        <div className={styles.name}>
          <h2>{title}</h2>
          <p>{subtitle}</p>
        </div>
        {actions}
      </header>
      {children}
    </Bevel>
  )
}

type CodePaneProps = Omit<FrameProps, 'children'> & {
  code: string
  spans: LineSpan[]
  /** algo: tô nền cả đoạn. ai: khoanh nét đứt. */
  mark: 'algo' | 'ai'
}

/** Mã của một bài với các đoạn trùng được đánh dấu. Mã luôn hiện dưới dạng chữ. */
export function CodePane({ code, spans, mark, actions, ...frame }: CodePaneProps) {
  const lines = code.split(/\r?\n/)
  const scroller = useRef<HTMLDivElement>(null)
  const position = useRef(-1)

  function goTo(step: 1 | -1) {
    const next = Math.min(Math.max(position.current + step, 0), spans.length - 1)
    position.current = next
    const block = scroller.current?.querySelector<HTMLElement>(`[data-span="${next}"]`)
    if (block) scroller.current?.scrollTo({ top: block.offsetTop, behavior: 'smooth' })
  }

  // Chia bài thành các khối liên tiếp: trong đoạn trùng và ngoài đoạn trùng.
  const blocks: { from: number; to: number; span?: number }[] = []
  let next = 1
  spans.forEach(({ from, to }, index) => {
    if (from > next) blocks.push({ from: next, to: from - 1 })
    blocks.push({ from: Math.max(from, next), to: Math.min(to, lines.length), span: index })
    next = Math.max(next, to + 1)
  })
  if (next <= lines.length) blocks.push({ from: next, to: lines.length })

  return (
    <Frame
      {...frame}
      actions={
        <>
          <p className={styles.count}>{spans.length} đoạn</p>
          <div className={styles.steps}>
            <IconButton
              icon="chevron-up"
              size="sm"
              label={`${frame.title}: đoạn trước`}
              disabled={spans.length === 0}
              className={styles.step}
              onClick={() => goTo(-1)}
            />
            <IconButton
              icon="chevron-down"
              size="sm"
              label={`${frame.title}: đoạn sau`}
              disabled={spans.length === 0}
              className={styles.step}
              onClick={() => goTo(1)}
            />
          </div>
          {actions}
        </>
      }
    >
      <div className={styles.body}>
        {/* Vùng cuộn phải nhận được focus thì mới cuộn được bằng bàn phím. */}
        {/* eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
        <div ref={scroller} className={styles.scroller} tabIndex={0} role="region" aria-label={`Mã của ${frame.title}`}>
          <div className={styles.lines}>
            {blocks.map(({ from, to, span }) => (
              <div
                key={from}
                data-span={span}
                className={cx(span !== undefined && mark === 'ai' && styles.aiBlock)}
              >
                {lines.slice(from - 1, to).map((line, index) => (
                  <CodeLine key={index} number={from + index} matched={span !== undefined && mark === 'algo'}>
                    {line}
                  </CodeLine>
                ))}
              </div>
            ))}
          </div>
        </div>
        <Minimap lines={lines} spans={spans} />
      </div>
    </Frame>
  )
}

const MAP = { width: 80, padding: 5, line: 6, maxHeight: 640 }

/** Bản đồ thu nhỏ của cả bài, cho thấy đoạn trùng nằm ở đâu. */
function Minimap({ lines, spans }: { lines: string[]; spans: LineSpan[] }) {
  const line = Math.min(MAP.line, MAP.maxHeight / lines.length)
  const inner = MAP.width - MAP.padding * 2
  const matched = (number: number) => spans.some(({ from, to }) => number >= from && number <= to)

  return (
    <svg
      className={styles.map}
      viewBox={`0 0 ${MAP.width} ${lines.length * line + MAP.padding * 2}`}
      aria-hidden
    >
      <g transform={`translate(${MAP.padding} ${MAP.padding})`}>
        {spans.map(({ from, to }) => (
          <rect
            key={from}
            y={(from - 1) * line}
            width={inner}
            height={(to - from + 1) * line}
            className={styles.mapSpan}
          />
        ))}
        {lines.map((text, index) => {
          const trimmed = text.trim()
          if (!trimmed) return null
          const indent = Math.min(text.length - text.trimStart().length, 40)
          return (
            <rect
              key={index}
              x={3 + indent}
              y={(index + 0.25) * line}
              width={Math.max(2, Math.min(trimmed.length, inner - 6 - indent))}
              height={line / 2}
              className={cx(styles.mapLine, matched(index + 1) && styles.mapLineMatched)}
            />
          )
        })}
      </g>
    </svg>
  )
}

type DiffPaneProps = Omit<FrameProps, 'children'> & { rows: DiffRow[]; side: 'left' | 'right' }

/** Một bên của phần khác biệt. Dòng trống giữ cho hai bên thẳng hàng. */
export function DiffPane({ rows, side, ...frame }: DiffPaneProps) {
  return (
    <Frame {...frame}>
      {/* eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
      <div className={styles.diff} tabIndex={0} role="region" aria-label={`Mã của ${frame.title}`}>
        <div className={styles.lines}>
          {rows.map((row, index) => {
            const line = row[side]
            if (!line) return <div key={index} className={styles.gap} />
            const kind = !line.changed ? 'same' : side === 'left' ? 'removed' : 'added'
            return (
              <DiffLine key={index} number={line.number} kind={kind}>
                {line.text}
              </DiffLine>
            )
          })}
        </div>
      </div>
    </Frame>
  )
}

/** Hai khung mã đặt cạnh nhau, khung hẹp thì xếp chồng. */
export function CodePair({ children }: { children: ReactNode }) {
  return <div className={styles.pair}>{children}</div>
}

const BONES = [30, 28, 20, 22, 0, 34, 52, 30, 42, 0, 20, 30, 14, 24, 48, 0, 24, 54, 14, 24, 47, 0, 26, 50, 16, 0, 30, 20]

export function CodePaneSkeleton({ title }: { title: string }) {
  return (
    <Frame title={title} subtitle={<span className={styles.boneTitle} />}>
      <div className={styles.bones} aria-hidden>
        {BONES.map((width, index) => (
          <span key={index} style={{ width: `${width}%` }} />
        ))}
      </div>
    </Frame>
  )
}
