import { useState } from 'react'
import { periods, usage, type ApiKey, type Period } from './fakeData'
import { Dropdown, PageHead } from './ui'

const number = new Intl.NumberFormat('vi-VN')
const hourLabel = (hour: number) => `${String(hour).padStart(2, '0')}:00`
// Màu gắn theo từng khóa để lọc không làm khóa đổi màu
const colors = ['#00c853', '#9699a5', '#4c8dff', '#e0a800']

export default function UsagePage({ keys, onDocs }: { keys: ApiKey[]; onDocs: () => void }) {
  const [period, setPeriod] = useState<Period>('Hôm nay')
  const [keyId, setKeyId] = useState('')
  const [mode, setMode] = useState<'type' | 'key'>('key')

  const selected = Object.entries(usage[period]).filter(([id]) => !keyId || id === keyId)
  const sum = (pick: (u: (typeof selected)[number][1]) => number) => selected.reduce((n, [, u]) => n + pick(u), 0)

  const hours = Array.from({ length: 24 }, (_, hour) => {
    const rows = selected.map(([id, u]) => ({ id, requests: u.hours[hour]?.[0] ?? 0, posts: u.hours[hour]?.[1] ?? 0 }))
    const total = rows.reduce((n, r) => n + r.requests, 0)
    const posts = rows.reduce((n, r) => n + r.posts, 0)
    return { hour, rows, total, posts }
  })
  const requests = hours.reduce((n, h) => n + h.total, 0)
  const posts = hours.reduce((n, h) => n + h.posts, 0)
  const max = Math.max(40, Math.ceil(Math.max(...hours.map((h) => h.total)) / 20) * 20)

  // Khóa đã thu hồi vẫn còn trong số liệu cũ nên ghi rõ để không nhầm
  const labelOf = (k: ApiKey) => (k.revoked ? `${k.name} (đã thu hồi)` : k.name)
  const nameOf = (id: string) => {
    const k = keys.find((x) => x.id === id)
    return k ? labelOf(k) : id
  }
  const colorOf = (id: string) => colors[Math.max(0, Object.keys(usage[period]).indexOf(id)) % colors.length]
  const series = mode === 'key'
    ? selected.map(([id]) => ({ id, label: nameOf(id), color: colorOf(id) }))
    : [{ id: 'get', label: 'Lấy kết quả (GET)', color: colors[0] }, { id: 'post', label: 'Tạo lượt quét (POST)', color: colors[1] }]
  const valueOf = (h: (typeof hours)[number], id: string) => {
    if (mode === 'key') return h.rows.find((r) => r.id === id)?.requests ?? 0
    return id === 'post' ? h.posts : h.total - h.posts
  }

  const postErrors = sum((u) => u.postErrors)
  const getErrors = sum((u) => u.getErrors)
  const endpoints = [
    { name: 'POST /api/v1/similarity/scans', total: posts, errors: postErrors },
    { name: 'GET /api/v1/similarity/scans/{scan_id}', total: requests - posts, errors: getErrors },
  ]

  const exportCsv = () => {
    const rows = [['ky', 'gio', 'khoa', 'yeu_cau', 'post', 'get']]
    for (const h of hours) {
      for (const r of h.rows.filter((r) => r.requests > 0)) {
        rows.push([period, hourLabel(h.hour), nameOf(r.id), `${r.requests}`, `${r.posts}`, `${r.requests - r.posts}`])
      }
    }
    // Ô bắt đầu bằng = + - @ bị Excel coi là công thức (tên khóa do người dùng đặt)
    const cell = (v: string) => `"${v.replace(/^[=+\-@]/, "'$&").replaceAll('"', '""')}"`
    const blob = new Blob(['﻿' + rows.map((r) => r.map(cell).join(',')).join('\r\n')], { type: 'text/csv' })
    const link = document.createElement('a')
    link.href = URL.createObjectURL(blob)
    link.download = 'muc-su-dung-api.csv'
    link.click()
    URL.revokeObjectURL(link.href)
  }

  return (
    <>
      <PageHead title="Usage"
        description="Theo dõi yêu cầu và mức sử dụng API. Giờ hiển thị theo GMT+7, dữ liệu có thể trễ tối đa 5 phút."
        action={<button type="button" className="dev-btn" onClick={onDocs}>Xem tài liệu API</button>} />

      <div className="dev-toolbar">
        <Dropdown label="Thời gian" value={period} onChange={(v) => setPeriod(v as Period)}
          options={periods.map((p) => ({ value: p, label: p }))} />
        <Dropdown label="Khóa API" value={keyId} onChange={setKeyId}
          options={[{ value: '', label: 'Tất cả' }, ...keys.map((k) => ({ value: k.id, label: labelOf(k) }))]} />
        <button type="button" className="dev-clear" onClick={() => { setPeriod('Hôm nay'); setKeyId('') }}>Xóa bộ lọc</button>
        <button type="button" className="dev-btn primary dev-end" onClick={exportCsv}>Xuất CSV</button>
      </div>

      <div className="dev-stats">
        <Stat label="Yêu cầu API" value={requests} unit="yêu cầu" />
        <Stat label="Bài nộp đã xử lý" value={sum((u) => u.submissions)} unit="bài" />
        <Stat label="Token AI" value={sum((u) => u.tokens)} unit="token" />
      </div>

      <section className="dev-card dev-chart">
        <div className="dev-chart-head">
          <h2>Yêu cầu API theo giờ · {number.format(requests)}</h2>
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
            {hours.map((h) => (
              <div key={h.hour} className="dev-hour">
                <div className="dev-stack">
                  {series.map((s) => (
                    <div key={s.id} style={{ height: (valueOf(h, s.id) / max) * 200, background: s.color }} />
                  ))}
                </div>
                {h.total > 0 && (
                  <div className="dev-tip">
                    <strong>{hourLabel(h.hour)} · {h.total} yêu cầu</strong>
                    {series.map((s) => <span key={s.id}>{s.label}: {valueOf(h, s.id)}</span>)}
                  </div>
                )}
                {[0, 8, 15, 23].includes(h.hour) && <span className="dev-x">{hourLabel(h.hour)}</span>}
              </div>
            ))}
          </div>
        </div>
        <ul className="dev-legend">
          {series.map((s) => <li key={s.id}><i style={{ background: s.color }} />{s.label}</li>)}
          {series.length === 0 && <li>Khóa này chưa có yêu cầu nào.</li>}
        </ul>
      </section>

      <h2 className="dev-section">Theo endpoint</h2>
      <div className="dev-card dev-table">
        <table>
          <thead>
            <tr><th style={{ width: '50%' }}>Endpoint</th><th>Yêu cầu</th><th>Thành công</th><th>Lỗi</th></tr>
          </thead>
          <tbody>
            {endpoints.map((e) => (
              <tr key={e.name}>
                <td className="dev-mono">{e.name}</td>
                <td>{e.total}</td>
                <td>{e.total - e.errors}</td>
                <td>{e.errors}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}

function Stat({ label, value, unit }: { label: string; value: number; unit: string }) {
  return (
    <div className="dev-card dev-stat">
      <span>{label}</span>
      <p><strong>{number.format(value)}</strong> <small>{unit}</small></p>
    </div>
  )
}
