import { useEffect, useMemo, useRef, useState, type CSSProperties } from 'react'
import { getUsage, listKeys, type Range, type Usage } from './portalApi'
import { assignColors, columnsOf, csvOf, type Mode } from './usageView'
import { toast } from './toast'
import { Dropdown, Method, PageHead, RangeSwitch, Switch } from './ui'

const number = new Intl.NumberFormat('vi-VN')
const percent = new Intl.NumberFormat('vi-VN', { style: 'percent', maximumFractionDigits: 1 })
// Màu gắn theo từng khóa để lọc không làm khóa đổi màu
// Màu cuối (xám) dùng chung cho các khóa vượt quá số màu
const colors = ['#34c47c', '#4f8ff0', '#e6b93a', '#e8709f', '#2fbccb', '#9a86ee', '#9ccc4a', '#f0797a', '#1f8f86', '#6f7fc4', '#85858b']
const types = [
  { id: 'get', label: 'Lấy kết quả (GET)', color: colors[0] },
  { id: 'post', label: 'Tạo lượt quét (POST)', color: colors[1] },
]

export default function UsagePage() {
  const [range, setRange] = useState<Range>('today')
  const [keyId, setKeyId] = useState('')
  const [mode, setMode] = useState<Mode>('key')
  // Chuỗi số liệu đang rê chuột ở chú thích: các chuỗi khác mờ đi
  const [hot, setHot] = useState<string | null>(null)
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
  const shownKeys = usage ? usage.keys.map((k) => k.id).filter((id) => columns.some((c) => c.values[id])) : []
  const keyColors = assignColors(shownKeys, [...colorOrder, ...keyOptions.map((k) => k.id)], colors)
  const series = mode === 'key'
    ? shownKeys.map((id) => ({ id, label: nameOf(id), color: keyColors[id] }))
    : types
  const peak = Math.max(0, ...columns.map((c) => c.total))
  const max = Math.max(40, Math.ceil(peak / 20) * 20)
  const unit = usage?.bucket === 'day' ? 'ngày' : 'giờ'
  // Nhãn trục x: đầu, giữa, cuối (theo giờ giữ 00, 08, 15, 23 như thiết kế)
  const tickAt = (i: number) => usage?.bucket === 'hour'
    ? [0, 8, 15, 23].includes(i)
    : i === 0 || i === columns.length - 1 || i === Math.floor((columns.length - 1) / 2)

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
        description="Số lượt gọi, bài nộp và token AI của từng khóa. Giờ hiển thị theo GMT+7."
        action={<button type="button" className="dev-btn" onClick={exportCsv} disabled={!usage}>Xuất CSV</button>} />

      <div className="dev-toolbar">
        <RangeSwitch value={range} onChange={setRange} />
        <Dropdown label="Khóa" value={keyId} onChange={setKeyId}
          options={[{ value: '', label: 'Tất cả' }, ...keyOptions.map((k) => ({ value: k.id, label: k.name }))]} />
        {(range !== 'today' || keyId) && (
          <button type="button" className="dev-clear" onClick={() => { setRange('today'); setKeyId('') }}>Xóa bộ lọc</button>
        )}
      </div>

      <dl className="dev-stats">
        <Stat label="Token AI đã dùng" value={stats?.totals.ai_tokens} main />
        <Stat label="Yêu cầu API" value={stats?.totals.requests} />
        <Stat label="Yêu cầu lỗi" value={failed} bad={!!failed}
          note={stats && failed ? `${percent.format(failed / stats.totals.requests)} số yêu cầu` : undefined} />
        <Stat label="Bài nộp đã xử lý" value={stats?.totals.submissions_processed} />
      </dl>

      <section className="dev-card dev-chart">
        <div className="dev-chart-head">
          <h2>Yêu cầu API theo {unit}</h2>
          <Switch label="Cách chia cột" value={mode} onChange={setMode}
            options={[{ value: 'key', label: 'Theo khóa' }, { value: 'type', label: 'Theo loại' }]} />
        </div>
        <div className="dev-plot">
          {[max, max / 2, 0].map((tick, i) => (
            <div key={i} className="dev-grid" style={{ top: `${i * 50}%` }}><span>{tick}</span></div>
          ))}
          {/* key: đổi bộ lọc thì cột mọc lại từ đáy */}
          <div key={query} className="dev-bars" style={{ '--count': columns.length } as CSSProperties}>
            {columns.map((c, i) => (
              <div key={c.start} className="dev-hour" style={{ '--index': i } as CSSProperties}>
                <div className="dev-stack">
                  {series.map((s) => (
                    <div key={s.id} data-dim={(hot !== null && hot !== s.id) || undefined}
                      style={{ height: `${((c.values[s.id] ?? 0) / max) * 100}%`, background: s.color }} />
                  ))}
                </div>
                {c.total > 0 && (
                  <div className="dev-tip">
                    <strong>{c.label}<b>{number.format(c.total)} yêu cầu</b></strong>
                    {series.map((s) => (
                      <span key={s.id}><i style={{ background: s.color }} />{s.label}<b>{number.format(c.values[s.id] ?? 0)}</b></span>
                    ))}
                  </div>
                )}
                {tickAt(i) && <span className="dev-x">{c.label}</span>}
              </div>
            ))}
          </div>
        </div>
        <ul className="dev-legend">
          {usage && series.length > 0 && peak > 0 && series.map((s) => (
            <li key={s.id} onPointerEnter={() => setHot(s.id)} onPointerLeave={() => setHot(null)}>
              <i style={{ background: s.color }} />{s.label}
            </li>
          ))}
          {!usage && !loadFailed && <li>Đang tải…</li>}
          {usage && peak === 0 && <li>Chưa có yêu cầu nào trong khoảng này</li>}
        </ul>
      </section>

      <section className="dev-group">
        <h2>Theo endpoint</h2>
        <div className="dev-card dev-table dev-endpoints">
          <table>
            <thead>
              <tr><th style={{ width: '55%' }}>Endpoint</th><th>Yêu cầu</th><th>Thành công</th><th>Lỗi</th></tr>
            </thead>
            <tbody>
              {!usage && <tr><td colSpan={4} className="dev-empty">{loadFailed ? 'Không tải được số liệu' : 'Đang tải…'}</td></tr>}
              {usage?.endpoints.length === 0 && <tr><td colSpan={4} className="dev-empty">Chưa có yêu cầu nào trong khoảng này</td></tr>}
              {usage?.endpoints.map((e) => {
                const [method, path] = e.endpoint.split(' ')
                return (
                  <tr key={e.endpoint}>
                    <td className="dev-mono"><Method name={method} />{path}</td>
                    <td data-label="Yêu cầu">{number.format(e.requests)}</td>
                    <td data-label="Thành công">{number.format(e.succeeded)}</td>
                    <td data-label="Lỗi" className={e.failed ? 'dev-bad' : undefined}>{number.format(e.failed)}</td>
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
    <div className={main ? 'dev-stat-main' : undefined}>
      <dt>{label}</dt>
      <dd className={bad ? 'dev-bad' : undefined}>{value === undefined ? '—' : number.format(shown)}{note && <small>{note}</small>}</dd>
    </div>
  )
}
