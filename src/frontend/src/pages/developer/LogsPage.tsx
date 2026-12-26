import { useEffect, useState } from 'react'
import { getRequests, listKeys, type Range, type RequestLog as Log } from './portalApi'
import { toast } from './toast'
import { Dropdown, Method, PageHead, RangeSwitch, Switch } from './ui'
import { formatTime, statusText } from './usageView'

const number = new Intl.NumberFormat('vi-VN')

type Show = 'all' | 'errors'

// Khóa cấu hình cũ không nằm trong danh sách khóa của máy chủ
const legacyKey = { value: 'legacy', label: 'Khóa cũ (cấu hình)' }

// Nhật ký từng lượt gọi API
export default function LogsPage() {
  const [range, setRange] = useState<Range>('7d')
  const [keyId, setKeyId] = useState('')
  const [keys, setKeys] = useState<{ value: string; label: string }[]>([])
  useEffect(() => {
    listKeys(undefined, true).then((ks) => setKeys(ks.map((k) => ({ value: k.id, label: k.revoked_at ? `${k.name} (đã thu hồi)` : k.name }))),
      (e: Error) => toast(e.message, 'error'))
  }, [])
  const [show, setShow] = useState<Show>('all')
  const [reload, setReload] = useState(0)
  // Dữ liệu kèm bộ lọc đã tạo ra nó. Đổi bộ lọc thì giữ bảng cũ (mờ đi) tới khi có dữ liệu mới
  const [loaded, setLoaded] = useState<{ query: string; log: Log } | null>(null)
  const [failed, setFailed] = useState(false)
  const [busy, setBusy] = useState(false)
  const query = `${range}|${keyId}|${show}`
  const log = loaded?.log
  const waiting = loaded !== null && loaded.query !== query && !failed

  useEffect(() => {
    let stale = false
    getRequests({ range, keyId, errorsOnly: show === 'errors' }).then((l) => {
      if (stale) return
      setLoaded({ query: `${range}|${keyId}|${show}`, log: l })
      setFailed(false)
    }, (e: Error) => { if (!stale) { setLoaded(null); setFailed(true); toast(e.message, 'error') } })
    return () => { stale = true }
  }, [range, keyId, show, reload])

  const more = async () => {
    if (!log?.next) return
    setBusy(true)
    try {
      const page = await getRequests({ range, keyId, errorsOnly: show === 'errors', before: log.next })
      // Chỉ nối khi vẫn đang xem đúng danh sách đã bấm
      setLoaded((now) => now?.query === query && now.log === log
        ? { query, log: { items: [...log.items, ...page.items], next: page.next } } : now)
    } catch (e) {
      toast((e as Error).message, 'error')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <PageHead title="Logs" description="Từng lượt gọi API, mới nhất ở trên. Giờ hiển thị theo GMT+7. Token AI hiện ở lượt tạo quét, sau khi quét xong."
        action={<button type="button" className="dev-btn" onClick={() => setReload(reload + 1)}>Làm mới</button>} />
      <div className="dev-toolbar">
        <RangeSwitch value={range} onChange={setRange} />
        <Dropdown label="Khóa" value={keyId} onChange={setKeyId} options={[{ value: '', label: 'Tất cả' }, ...keys, legacyKey]} />
        <Switch label="Lượt gọi hiển thị" value={show} onChange={setShow}
          options={[{ value: 'all', label: 'Tất cả' }, { value: 'errors', label: 'Chỉ lỗi' }]} />
      </div>
      <div className="dev-card dev-table dev-log" aria-busy={waiting}>
        <table>
          <thead>
            <tr>
              <th style={{ width: '16%' }}>Thời điểm</th>
              <th style={{ width: '36%' }}>Endpoint</th>
              <th style={{ width: '17%' }}>Khóa</th>
              <th>Kết quả</th>
              <th style={{ width: '11%' }}>Token AI</th>
            </tr>
          </thead>
          <tbody>
            {!log && <tr><td colSpan={5} className="dev-empty">{failed ? 'Không tải được nhật ký' : 'Đang tải…'}</td></tr>}
            {log?.items.length === 0 && (
              <tr><td colSpan={5} className="dev-empty">{show === 'errors' ? 'Không có lượt gọi lỗi' : 'Chưa có lượt gọi nào'} trong khoảng này</td></tr>
            )}
            {log?.items.map((r) => {
              const [method, path] = r.endpoint.split(' ')
              const ok = r.status_code >= 200 && r.status_code < 300
              return (
                <tr key={r.id} data-failed={!ok || undefined}>
                  <td>{formatTime(r.created_at)}</td>
                  <td className="dev-mono"><Method name={method} />{path}</td>
                  <td>{r.key_name}</td>
                  <td><span className="dev-status" data-ok={ok}><b className="dev-mono">{r.status_code}</b>{statusText(r.status_code)}</span></td>
                  <td data-label="Token AI">{r.ai_tokens === null ? '—' : number.format(r.ai_tokens)}</td>
                </tr>
              )
            })}
          </tbody>
        </table>
        {log?.next && <button type="button" className="dev-more" disabled={busy || waiting} onClick={more}>{busy ? 'Đang tải…' : 'Xem thêm'}</button>}
      </div>
    </>
  )
}
