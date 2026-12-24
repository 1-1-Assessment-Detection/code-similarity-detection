import { useEffect, useMemo, useState } from 'react'
import { getUsage, listKeys, type Range, type Usage } from './portalApi'
import { assignColors, columnsOf, csvOf, type Mode } from './usageView'
import { Dropdown, PageHead } from './ui'

const number = new Intl.NumberFormat('vi-VN')
const ranges: { value: Range; label: string }[] = [
  { value: 'today', label: 'Hôm nay' },
  { value: '7d', label: '7 ngày' },
  { value: '30d', label: '30 ngày' },
]
// Hai màu đầu theo Figma; màu gắn theo từng khóa để lọc không làm khóa đổi màu
const colors = ['#00c853', '#9699a5', '#4c8dff', '#e0a800', '#c58af9']
const types = [
  { id: 'get', label: 'Lấy kết quả (GET)', color: colors[0] },
  { id: 'post', label: 'Tạo lượt quét (POST)', color: colors[1] },
]

export default function UsagePage({ onDocs }: { onDocs: () => void }) {
  const [range, setRange] = useState<Range>('today')
  const [keyId, setKeyId] = useState('')
  const [mode, setMode] = useState<Mode>('key')
  // Số liệu kèm bộ lọc đã tạo ra nó: đổi bộ lọc thì chờ số mới, không hiện số của bộ lọc cũ
  const [loaded, setLoaded] = useState<{ query: string; data: Usage } | null>(null)
  const query = `${range}|${keyId}`
  const usage = loaded?.query === query ? loaded.data : null
  const [error, setError] = useState('')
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
    }, (e: Error) => setError(e.message))
  }, [])

  useEffect(() => {
    let stale = false
    getUsage({ range, keyId: keyId || undefined }).then((u) => {
      if (stale) return
      setLoaded({ query: `${range}|${keyId}`, data: u })
      setError('')
      if (!keyId) setSeenKeys(u.keys)
    }, (e: Error) => { if (!stale) setError(e.message) })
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

  return (
    <>
      <PageHead title="Usage"
        description="Theo dõi yêu cầu và mức sử dụng API. Giờ hiển thị theo GMT+7, dữ liệu có thể trễ tối đa 5 phút."
        action={<button type="button" className="dev-btn" onClick={onDocs}>Xem tài liệu API</button>} />

      <div className="dev-toolbar">
        <Dropdown label="Thời gian" value={range} onChange={(v) => setRange(v as Range)} options={ranges} />
        <Dropdown label="Khóa API" value={keyId} onChange={setKeyId}
          options={[{ value: '', label: 'Tất cả' }, ...keyOptions.map((k) => ({ value: k.id, label: k.name }))]} />
        <button type="button" className="dev-clear" onClick={() => { setRange('today'); setKeyId('') }}>Xóa bộ lọc</button>
        <button type="button" className="dev-btn primary dev-end" onClick={exportCsv} disabled={!usage}>Xuất CSV</button>
      </div>

      {error && <p className="dev-error" role="alert">{error}</p>}

      <div className="dev-stats">
        <Stat label="Yêu cầu API" value={usage?.totals.requests} unit="yêu cầu" />
        <Stat label="Bài nộp đã xử lý" value={usage?.totals.submissions_processed} unit="bài" />
        <Stat label="Token AI" value={usage?.totals.ai_tokens} unit="token" />
      </div>

      <section className="dev-card dev-chart">
        <div className="dev-chart-head">
          <h2>Yêu cầu API theo {unit} · {usage ? number.format(usage.totals.requests) : '—'}</h2>
          <div className="dev-switch" role="group" aria-label="Cách chia cột">
            <button type="button" aria-pressed={mode === 'type'} onClick={() => setMode('type')}>Theo loại</button>
            <button type="button" aria-pressed={mode === 'key'} onClick={() => setMode('key')}>Theo khóa</button>
          </div>
        </div>
        <div className="dev-plot">
          {[max, max / 2, 0].map((tick, i) => (
            <div key={tick} className="dev-grid" style={{ top: 11 + i * 100 }}><span>{tick}</span></div>
          ))}
          <div className="dev-bars">
            {columns.map((c, i) => (
              <div key={c.start} className="dev-hour">
                <div className="dev-stack">
                  {series.map((s) => (
                    <div key={s.id} style={{ height: ((c.values[s.id] ?? 0) / max) * 200, background: s.color }} />
                  ))}
                </div>
                {c.total > 0 && (
                  <div className="dev-tip">
                    <strong>{c.label} · {c.total} yêu cầu</strong>
                    {series.map((s) => <span key={s.id}>{s.label}: {c.values[s.id] ?? 0}</span>)}
                  </div>
                )}
                {tickAt(i) && <span className="dev-x">{c.label}</span>}
              </div>
            ))}
          </div>
        </div>
        <ul className="dev-legend">
          {usage && series.length > 0 && peak > 0 && series.map((s) => <li key={s.id}><i style={{ background: s.color }} />{s.label}</li>)}
          {!usage && !error && <li>Đang tải…</li>}
          {usage && peak === 0 && <li>Chưa có yêu cầu nào trong khoảng này.</li>}
        </ul>
      </section>

      <h2 className="dev-section">Theo endpoint</h2>
      <div className="dev-card dev-table">
        <table>
          <thead>
            <tr><th style={{ width: '50%' }}>Endpoint</th><th>Yêu cầu</th><th>Thành công</th><th>Lỗi</th></tr>
          </thead>
          <tbody>
            {!usage && <tr><td colSpan={4} className="dev-empty">{error ? 'Không tải được số liệu.' : 'Đang tải…'}</td></tr>}
            {usage?.endpoints.length === 0 && <tr><td colSpan={4} className="dev-empty">Chưa có yêu cầu nào trong khoảng này.</td></tr>}
            {usage?.endpoints.map((e) => (
              <tr key={e.endpoint}>
                <td className="dev-mono">{e.endpoint}</td>
                <td>{number.format(e.requests)}</td>
                <td>{number.format(e.succeeded)}</td>
                <td>{number.format(e.failed)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function Stat({ label, value, unit }: { label: string; value: number | undefined; unit: string }) {
  return (
    <div className="dev-card dev-stat">
      <span>{label}</span>
      <p><strong>{value === undefined ? '—' : number.format(value)}</strong> <small>{unit}</small></p>
    </div>
  )
}
