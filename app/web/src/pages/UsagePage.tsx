import { useEffect, useMemo, useState } from 'react'
import { go } from '../route.ts'
import { getUsage, listKeys, listProjects, type Project, type Range, type Usage } from '../api.ts'
import { BarChart, type Column, type Series } from '../components/BarChart.tsx'
import { FilterSelect, type Option } from '../components/FilterSelect.tsx'
import { assignColors } from '../colors.ts'
import { formatNumber, toCsv } from '../format.ts'

const RANGES: Option[] = [
  { id: 'today', name: 'Hôm nay' },
  { id: '7d', name: '7 ngày' },
  { id: '30d', name: '30 ngày' },
]

// Hai màu đầu theo Figma (xanh lá, xám); từ khóa thứ 6 gộp vào "Khác"
const COLORS = ['#00c853', '#9699a5', '#4c9aff', '#f2a93b', '#c58af9']
const OTHER = { id: '__other', name: 'Khác', color: '#6b6e76' }
// Khóa cấu hình cũ (id "legacy") có màu riêng, không chiếm màu của các khóa mới
const LEGACY_COLOR = '#e6e7ea'
// Thứ tự cố định cho chế độ "Theo loại"
const ENDPOINTS = ['POST /api/v1/similarity/scans', 'GET /api/v1/similarity/scans/{scanId}']

type Mode = 'endpoint' | 'key'

// Figma 01
export function UsagePage({ params }: { params: URLSearchParams }) {
  const [range, setRange] = useState<Range>('today')
  // Dự án lấy theo địa chỉ (#/usage?project=…): tải lại trang, Back/Forward đều đúng bộ lọc
  const projectId = params.get('project')
  // Khóa đã chọn chỉ có nghĩa trong dự án lúc chọn; đổi dự án (kể cả bằng Back) thì về "Tất cả"
  const [keyPick, setKeyPick] = useState<{ project: string | null; id: string | null }>({ project: null, id: null })
  const keyId = keyPick.project === projectId ? keyPick.id : null
  const setKeyId = (id: string | null) => setKeyPick({ project: projectId, id })
  const [mode, setMode] = useState<Mode>('key')
  const [projects, setProjects] = useState<Project[]>([])
  const [activeKeys, setActiveKeys] = useState<Option[]>([])
  // Số liệu kèm bộ lọc đã tạo ra nó: đổi bộ lọc mà tải lỗi thì không hiện/xuất số liệu của bộ lọc cũ
  const [loaded, setLoaded] = useState<{ query: string; data: Usage } | null>(null)
  const query = `${range}|${projectId ?? ''}|${keyId ?? ''}`
  const usage = loaded?.query === query ? loaded.data : null
  const [error, setError] = useState<string | null>(null)
  const [seenKeys, setSeenKeys] = useState<Usage['keys']>([])
  // Thứ tự mọi khóa từng tạo (cũ trước, kể cả đã thu hồi) để giữ màu cố định
  const [colorOrder, setColorOrder] = useState<string[]>([])

  useEffect(() => { listProjects().then(setProjects, e => setError(e.message)) }, [])
  useEffect(() => {
    listKeys(undefined, true).then(ks => setColorOrder(ks.map(k => k.id).reverse()), () => {})
  }, [])
  useEffect(() => {
    let stale = false
    listKeys(projectId ?? undefined).then(
      ks => { if (!stale) setActiveKeys(ks.map(k => ({ id: k.id, name: k.name })).reverse()) },
      e => { if (!stale) setError(e.message) })
    return () => { stale = true }
  }, [projectId])
  useEffect(() => {
    let stale = false
    getUsage({ range, projectId: projectId ?? undefined, keyId: keyId ?? undefined })
      .then(u => {
        if (stale) return
        setLoaded({ query: `${range}|${projectId ?? ''}|${keyId ?? ''}`, data: u }); setError(null)
        if (keyId === null) setSeenKeys(u.keys)
      }, e => { if (!stale) setError(e.message) })
    return () => { stale = true }
  }, [range, projectId, keyId])

  // Khóa có thể chọn: khóa đang hoạt động (cũ trước, để màu không đổi khi tạo khóa mới)
  // + khóa đã thu hồi/khóa cấu hình cũ có phát sinh trong khoảng
  const keyOptions = useMemo(() => {
    const list: Option[] = [...activeKeys]
    for (const k of seenKeys) {
      if (!list.some(o => o.id === k.id)) list.push({ id: k.id, name: k.revoked ? `${k.name} (đã thu hồi)` : k.name })
    }
    return list
  }, [activeKeys, seenKeys])

  const keyNames = useMemo(() => Object.fromEntries(keyOptions.map(o => [o.id, o.name])), [keyOptions])

  const pickProject = (id: string | null) => go('usage', id ? { project: id } : undefined)
  const clear = () => { setRange('today'); setKeyPick({ project: null, id: null }); pickProject(null) }

  const exportCsv = () => {
    if (!usage) return
    const blob = new Blob(['\uFEFF' + toCsv(usage, keyNames)], { type: 'text/csv;charset=utf-8' })
    const a = document.createElement('a')
    a.href = URL.createObjectURL(blob)
    a.download = `usage-${range}.csv`
    a.click()
    URL.revokeObjectURL(a.href)
  }

  return (
    <>
      <header className="page-head">
        <div>
          <h1>Usage</h1>
          <p className="lead">Theo dõi yêu cầu và mức sử dụng API. Giờ hiển thị theo GMT+7, dữ liệu có thể trễ tối đa 5 phút.</p>
        </div>
        <button className="btn" onClick={() => go('docs')}>Xem tài liệu API</button>
      </header>

      <div className="toolbar">
        <FilterSelect label="Thời gian" options={RANGES} value={range} allLabel={null} onChange={id => setRange((id ?? 'today') as Range)} />
        <FilterSelect label="Dự án" options={projects} value={projectId} onChange={pickProject} search="Tìm dự án" />
        <FilterSelect label="Khóa API" options={keyOptions} value={keyId} onChange={setKeyId} search="Tìm khóa" />
        <button className="link-btn" onClick={clear}>Xóa bộ lọc</button>
        <span className="grow" />
        <button className="btn primary" onClick={exportCsv} disabled={!usage}>Xuất CSV</button>
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      <div className="stats">
        <Stat title="Yêu cầu API" value={usage?.totals.requests} unit="yêu cầu" />
        <Stat title="Bài nộp đã xử lý" value={usage?.totals.submissions_processed} unit="bài" />
        <Stat title="Token AI" value={usage?.totals.ai_tokens} unit="token" />
      </div>

      {usage && <UsageChart usage={usage} mode={mode} setMode={setMode} keyNames={keyNames} keyOrder={[...colorOrder, ...keyOptions.map(o => o.id)]} />}

      <h2 className="section-title">Theo endpoint</h2>
      <div className="card table-wrap">
        <table className="table">
          <thead>
            <tr><th className="w-half">Endpoint</th><th>Yêu cầu</th><th>Thành công</th><th>Lỗi</th></tr>
          </thead>
          <tbody>
            {!usage && <tr><td colSpan={4} className="empty">{error ? 'Không tải được số liệu.' : 'Đang tải…'}</td></tr>}
            {usage?.endpoints.length === 0 && <tr><td colSpan={4} className="empty">Chưa có yêu cầu nào trong khoảng này.</td></tr>}
            {usage?.endpoints.map(e => (
              <tr key={e.endpoint}>
                <td className="mono endpoint">{e.endpoint}</td>
                <td>{formatNumber(e.requests)}</td>
                <td>{formatNumber(e.succeeded)}</td>
                <td>{formatNumber(e.failed)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function Stat({ title, value, unit }: { title: string; value: number | undefined; unit: string }) {
  return (
    <div className="card stat">
      <span className="muted">{title}</span>
      <div><strong>{value === undefined ? '—' : formatNumber(value)}</strong> <small>{unit}</small></div>
    </div>
  )
}

function UsageChart({ usage, mode, setMode, keyNames, keyOrder }: {
  usage: Usage; mode: Mode; setMode: (m: Mode) => void; keyNames: Record<string, string>; keyOrder: string[]
}) {
  const hourly = usage.bucket === 'hour'

  // Màu đi theo khóa/endpoint (thứ tự cố định), không theo thứ hạng; quá 5 nhóm gộp "Khác"
  const { series, columns } = useMemo(() => {
    const pick = (b: Usage['series'][number]) => (mode === 'key' ? b.by_key : b.by_endpoint)
    const used = new Set(usage.series.flatMap(b => Object.keys(pick(b))))
    const order = mode === 'key'
      ? [...keyOrder, ...[...used].filter(id => !keyOrder.includes(id))]
      : [...ENDPOINTS, ...[...used].filter(e => !ENDPOINTS.includes(e)).sort()]
    const ids = [...new Set(order)].filter(id => used.has(id))
    const main = ids.slice(0, ids.length > COLORS.length ? COLORS.length - 1 : COLORS.length)
    const colors: Record<string, string> = { ...assignColors(main.filter(id => id !== 'legacy'), [...new Set(order)], COLORS), legacy: LEGACY_COLOR }
    const series: Series[] = main.map(id => ({ id, name: mode === 'key' ? keyNames[id] ?? id : id, color: colors[id] }))
    if (main.length < ids.length) series.push(OTHER)
    const columns: Column[] = usage.series.map(b => {
      const values: Record<string, number> = {}
      for (const [id, n] of Object.entries(pick(b))) {
        const to = main.includes(id) ? id : OTHER.id
        values[to] = (values[to] ?? 0) + n
      }
      const d = b.start
      return {
        label: hourly ? d.slice(11, 16) : `${d.slice(8, 10)}/${d.slice(5, 7)}`,
        tip: hourly ? `${d.slice(11, 16)} · ${d.slice(8, 10)}/${d.slice(5, 7)}` : `${d.slice(8, 10)}/${d.slice(5, 7)}/${d.slice(0, 4)}`,
        values,
      }
    })
    return { series, columns }
  }, [usage, mode, keyNames, keyOrder, hourly])

  return (
    <section className="card chart-card">
      <div className="chart-head">
        <h3>Yêu cầu API theo {hourly ? 'giờ' : 'ngày'} · {formatNumber(usage.totals.requests)}</h3>
        <span className="grow" />
        <div className="segmented" role="group" aria-label="Cách chia cột">
          <button className={mode === 'endpoint' ? 'on' : ''} aria-pressed={mode === 'endpoint'} onClick={() => setMode('endpoint')}>Theo loại</button>
          <button className={mode === 'key' ? 'on' : ''} aria-pressed={mode === 'key'} onClick={() => setMode('key')}>Theo khóa</button>
        </div>
      </div>
      <BarChart columns={columns} series={series} />
      {series.length > 0 && (
        <ul className="legend">
          {series.map(s => <li key={s.id}><i style={{ background: s.color }} />{s.name}</li>)}
        </ul>
      )}
    </section>
  )
}
