import { useEffect, useMemo, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { getUsage, listKeys, type Range, type Usage } from './portalApi'
import { assignColors, columnsOf, csvOf, roundMax, topOf, type Column } from './usageView'
import { toast } from './toast'
import { Dropdown, Method, PageHead, RangeSwitch, Switch } from './ui'

const number = new Intl.NumberFormat('vi-VN')
// Nhãn trục gọn: 100K, 1.2M
const compact = new Intl.NumberFormat('en', { notation: 'compact' })
const legendLimit = 6
const percent = new Intl.NumberFormat('vi-VN', { style: 'percent', maximumFractionDigits: 1 })
// Màu gắn theo từng khóa để lọc không làm khóa đổi màu
// Màu cuối (xám) dùng chung cho các khóa vượt quá số màu
const colors = ['#34c47c', '#4f8ff0', '#e6b93a', '#e8709f', '#2fbccb', '#9a86ee', '#9ccc4a', '#f0797a', '#1f8f86', '#6f7fc4', '#85858b']
const types = [
  { id: 'get', label: 'GET scan result', color: colors[0] },
  { id: 'post', label: 'POST create scan', color: colors[1] },
]

export default function UsagePage() {
  const [range, setRange] = useState<Range>('today')
  const [keyId, setKeyId] = useState('')
  const [mode, setMode] = useState<'key' | 'type'>('key')
  // Số liệu kèm bộ lọc đã tạo ra nó: đổi bộ lọc thì chờ số mới, không hiện số của bộ lọc cũ
  const [loaded, setLoaded] = useState<{ query: string; data: Usage } | null>(null)
  const query = `${range}|${keyId}`
  const usage = loaded?.query === query ? loaded.data : null
  const [loadFailed, setLoadFailed] = useState(false)
  // Khóa đang dùng được (cũ trước) + khóa đã thu hồi / khóa cấu hình có phát sinh trong khoảng
  const [activeKeys, setActiveKeys] = useState<{ id: string; name: string }[]>([])
  const [seenKeys, setSeenKeys] = useState<Usage['keys']>([])
  // Thứ tự mọi khóa từng tạo (kể cả đã thu hồi) để giữ màu cố định
  const [colorOrder, setColorOrder] = useState<string[]>([])

  useEffect(() => {
    listKeys(undefined, true).then((ks) => {
      const oldestFirst = [...ks].reverse()
      setColorOrder(oldestFirst.map((k) => k.id))
      setActiveKeys(oldestFirst.filter((k) => !k.revoked_at))
    }, (e: Error) => toast(e.message, 'error'))
  }, [])

  useEffect(() => {
    let stale = false
    getUsage({ range, keyId: keyId || undefined }).then((u) => {
      if (stale) return
      setLoaded({ query: `${range}|${keyId}`, data: u })
      setLoadFailed(false)
      if (!keyId) setSeenKeys(u.keys)
    }, (e: Error) => { if (!stale) { setLoadFailed(true); toast(e.message, 'error') } })
    return () => { stale = true }
  }, [range, keyId])

  const keyOptions = useMemo(() => {
    const list = [...activeKeys]
    for (const k of seenKeys) {
      if (!list.some((o) => o.id === k.id)) list.push({ id: k.id, name: k.revoked ? `${k.name} (đã thu hồi)` : k.name })
    }
    return list
  }, [activeKeys, seenKeys])
  const nameOf = (id: string) => keyOptions.find((k) => k.id === id)?.name ?? usage?.keys.find((k) => k.id === id)?.name ?? id

  const columns = usage ? columnsOf(usage, mode) : []
  const tokenColumns = usage ? columnsOf(usage, 'token') : []
  const keysIn = (cols: Column[]) => usage ? usage.keys.map((k) => k.id).filter((id) => cols.some((c) => c.values[id])) : []
  const requestKeys = keysIn(mode === 'key' ? columns : [])
  const tokenKeys = keysIn(tokenColumns)
  // Hai biểu đồ dùng chung màu cho cùng một khóa
  const keyColors = assignColors([...new Set([...tokenKeys, ...requestKeys])], [...colorOrder, ...keyOptions.map((k) => k.id)], colors)
  // Khóa có màu riêng đứng trước, các khóa dùng chung màu xám đứng sau
  const shared = colors[colors.length - 1]
  const seriesOf = (ids: string[]) => ids.map((id) => ({ id, label: nameOf(id), color: keyColors[id] }))
    .sort((a, b) => Number(a.color === shared) - Number(b.color === shared))
  const waiting = usage ? undefined : loadFailed ? 'Không tải được số liệu' : 'Đang tải…'
  const chart = { bucket: usage?.bucket, query, waiting }

  const exportCsv = () => {
    if (!usage) return
    const names = Object.fromEntries([...keyOptions, ...usage.keys].map((k) => [k.id, nameOf(k.id)]))
    const blob = new Blob(['\uFEFF' + csvOf(usage, names)], { type: 'text/csv;charset=utf-8' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = `muc-su-dung-api-${range}.csv`
    link.click()
    URL.revokeObjectURL(link.href)
  }

  // Các ô số giữ giá trị cũ trong lúc chờ rồi chạy sang số mới; tải lỗi thì hiện gạch ngang
  const stats = usage ?? (loadFailed ? undefined : loaded?.data)
  const failed = stats?.endpoints.reduce((n, e) => n + e.failed, 0)

  return (
    <>
      <PageHead title="Mức sử dụng"
        description="Số API request, bài nộp và AI token đã dùng. Giờ hiển thị theo GMT+7."
        action={<button type="button" className="dev-btn" onClick={exportCsv} disabled={!usage}>Xuất CSV</button>} />

      <div className="dev-toolbar">
        <RangeSwitch value={range} onChange={setRange} />
        <Dropdown label="API key" value={keyId} onChange={setKeyId}
          options={[{ value: '', label: 'Tất cả' }, ...keyOptions.map((k) => ({ value: k.id, label: k.name }))]} />
        {(range !== 'today' || keyId) && (
          <button type="button" className="dev-clear" onClick={() => { setRange('today'); setKeyId('') }}>Xóa bộ lọc</button>
        )}
      </div>

      <dl className="dev-stats">
        <Stat label="AI tokens" value={stats?.totals.ai_tokens} main />
        <Stat label="API requests" value={stats?.totals.requests} />
        <Stat label="Failed requests" value={failed} bad={!!failed}
          note={stats && failed ? `${percent.format(failed / stats.totals.requests)} error rate` : undefined} />
        <Stat label="Submissions processed" value={stats?.totals.submissions_processed} />
      </dl>

      <div className="dev-charts">
        <Chart {...chart} title="AI tokens" total={stats?.totals.ai_tokens} measure="tokens" columns={tokenColumns} series={seriesOf(tokenKeys)}
          maxOf={roundMax} empty="Chưa có AI token nào trong khoảng này" />
        <Chart {...chart} title="API requests" total={stats?.totals.requests} measure="requests" columns={columns} series={mode === 'key' ? seriesOf(requestKeys) : types}
          maxOf={(peak) => Math.max(10, Math.ceil(peak / 10) * 10)} empty="Chưa có request nào trong khoảng này"
          action={<Switch label="Cách chia cột" value={mode} onChange={setMode}
            options={[{ value: 'key', label: 'By key' }, { value: 'type', label: 'By endpoint' }]} />} />
      </div>

      <section className="dev-group">
        <h2>Requests by endpoint</h2>
        <div className="dev-card dev-table dev-endpoints">
          <table>
            <thead>
              <tr><th style={{ width: '55%' }}>Endpoint</th><th>Requests</th><th>Succeeded</th><th>Failed</th></tr>
            </thead>
            <tbody>
              {!usage && <tr><td colSpan={4} className="dev-empty">{loadFailed ? 'Không tải được số liệu' : 'Đang tải…'}</td></tr>}
              {usage?.endpoints.length === 0 && <tr><td colSpan={4} className="dev-empty">Chưa có request nào trong khoảng này</td></tr>}
              {usage?.endpoints.map((e) => {
                const [method, path] = e.endpoint.split(' ')
                return (
                  <tr key={e.endpoint}>
                    <td className="dev-mono"><Method name={method} />{path}</td>
                    <td data-label="Requests">{number.format(e.requests)}</td>
                    <td data-label="Succeeded">{number.format(e.succeeded)}</td>
                    <td data-label="Failed" className={e.failed ? 'dev-bad' : undefined}>{number.format(e.failed)}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </section>
    </>
  )
}

// Biểu đồ cột chồng theo thời gian
function Chart({ title, total, measure, columns, series, maxOf, empty, waiting, bucket, query, action }: {
  title: string
  total?: number                        // tổng của cả khoảng, hiện cạnh tiêu đề
  measure: string                       // đơn vị trong chú thích khi rê chuột
  columns: Column[]
  series: { id: string; label: string; color: string }[]
  maxOf: (peak: number) => number       // đỉnh trục y theo cột cao nhất
  empty: string
  waiting?: string                      // chưa có số liệu: đang tải hoặc lỗi
  bucket?: Usage['bucket']
  query: string
  action?: ReactNode
}) {
  // Chuỗi số liệu đang rê chuột ở chú thích: các chuỗi khác mờ đi
  const [hot, setHot] = useState<string | null>(null)
  // Nhiều khóa thì chú thích chỉ hiện 6 khóa đầu, bấm để xem hết
  const [allShown, setAllShown] = useState(false)
  const legend = allShown || series.length <= legendLimit ? series : series.slice(0, legendLimit)
  const peak = Math.max(0, ...columns.map((c) => c.total))
  const max = maxOf(peak)
  const shown = useCount(total)
  // Nhãn trục x: đầu, giữa, cuối (theo giờ giữ 00, 08, 15, 23 như thiết kế)
  const tickAt = (i: number) => bucket === 'hour'
    ? [0, 8, 15, 23].includes(i)
    : i === 0 || i === columns.length - 1 || i === Math.floor((columns.length - 1) / 2)
  return (
    <section className="dev-card dev-chart">
      <div className="dev-chart-head">
        <h2>{title}<span>{total === undefined ? '—' : number.format(shown)}</span></h2>
        {action}
      </div>
      <div className="dev-plot">
        {[max, max / 2, 0].map((tick, i) => (
          <div key={i} className="dev-grid" style={{ top: `${i * 50}%` }}><span>{compact.format(tick)}</span></div>
        ))}
        {/* key: đổi bộ lọc thì cột mọc lại từ đáy */}
        <div key={query} className="dev-bars" style={{ '--count': columns.length } as CSSProperties}>
          {columns.map((c, i) => {
            const tip = topOf(series, c.values, 6)
            return <div key={c.start} className="dev-hour" style={{ '--index': i } as CSSProperties}>
              <div className="dev-stack">
                {series.map((s) => (
                  <div key={s.id} data-dim={(hot !== null && hot !== s.id) || undefined}
                    style={{ height: `${((c.values[s.id] ?? 0) / max) * 100}%`, background: s.color }} />
                ))}
              </div>
              {c.total > 0 && (
                <div className="dev-tip">
                  <strong>{c.label}<b>{number.format(c.total)} {measure}</b></strong>
                  {tip.rows.map((s) => (
                    <span key={s.id}><i style={{ background: s.color }} /><em>{s.label}</em><b>{number.format(s.value)}</b></span>
                  ))}
                  {tip.rest.count > 0 && <span>và {tip.rest.count} khóa khác<b>{number.format(tip.rest.value)}</b></span>}
                </div>
              )}
              {tickAt(i) && <span className="dev-x">{c.label}</span>}
            </div>
          })}
        </div>
      </div>
      <ul className="dev-legend">
        {!waiting && peak > 0 && legend.map((s) => (
          <li key={s.id} onPointerEnter={() => setHot(s.id)} onPointerLeave={() => setHot(null)}>
            <i style={{ background: s.color }} />{s.label}
          </li>
        ))}
        {!waiting && peak > 0 && series.length > legendLimit && (
          <li><button type="button" className="dev-clear" onClick={() => setAllShown(!allShown)}>{allShown ? 'Thu gọn' : `Xem thêm ${series.length - legendLimit} khóa`}</button></li>
        )}
        {(waiting || peak === 0) && <li>{waiting ?? empty}</li>}
      </ul>
    </section>
  )
}

// Số chạy dần từ giá trị đang hiện tới giá trị mới
function useCount(target = 0) {
  const [shown, setShown] = useState(0)
  const current = useRef(0)
  useEffect(() => {
    const from = current.current
    const duration = window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 350
    const start = performance.now()
    let frame = requestAnimationFrame(function step(now) {
      const t = duration ? Math.min(1, Math.max(0, now - start) / duration) : 1
      current.current = Math.round(from + (target - from) * (1 - (1 - t) ** 3))
      setShown(current.current)
      if (t < 1) frame = requestAnimationFrame(step)
    })
    return () => cancelAnimationFrame(frame)
  }, [target])
  return shown
}

function Stat({ label, value, note, bad = false, main = false }: {
  label: string
  value: number | undefined
  note?: string
  bad?: boolean
  main?: boolean      // số chính của trang, hiện to hơn
}) {
  const shown = useCount(value)
  return (
    <div className={main ? 'dev-card dev-stat-main' : 'dev-card'}>
      <dt>{label}</dt>
      <dd className={bad ? 'dev-bad' : undefined}>{value === undefined ? '—' : number.format(shown)}{note && <small>{note}</small>}</dd>
    </div>
  )
}
