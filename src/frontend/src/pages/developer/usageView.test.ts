import assert from 'node:assert/strict'
import { test } from 'node:test'
import type { Usage } from './portalApi.ts'
import { assignColors, columnsOf, csvOf, formatDate, formatTime, statusText, shortId } from './usageView.ts'

const usage = (bucket: 'hour' | 'day', series: Usage['series']): Usage => ({
  range: bucket === 'hour' ? 'today' : '7d', bucket,
  totals: { requests: 0, submissions_processed: 0, ai_tokens: 0 },
  keys: [], series, endpoints: [],
})

test('cột theo giờ có nhãn HH:00 và cộng số yêu cầu của từng khóa', () => {
  const u = usage('hour', [
    { start: '2026-12-24T00:00:00+07:00', by_key: {}, by_endpoint: {} },
    { start: '2026-12-24T09:00:00+07:00', by_key: { a: 3, legacy: 2 }, by_endpoint: {} },
  ])
  const cols = columnsOf(u, 'key')
  assert.deepEqual(cols.map(c => c.label), ['00:00', '09:00'])
  assert.equal(cols[1].total, 5)
  assert.deepEqual(cols[1].values, { a: 3, legacy: 2 })
})

test('cột theo ngày có nhãn DD/MM', () => {
  const cols = columnsOf(usage('day', [{ start: '2026-12-24T00:00:00+07:00', by_key: {}, by_endpoint: {} }]), 'key')
  assert.equal(cols[0].label, '24/12')
})

test('chế độ Theo loại gom endpoint thành POST và GET', () => {
  const u = usage('hour', [{
    start: '2026-12-24T10:00:00+07:00', by_key: { a: 6 },
    by_endpoint: { 'POST /api/v1/similarity/scans': 2, 'GET /api/v1/similarity/scans/{scanId}': 4 },
  }])
  assert.deepEqual(columnsOf(u, 'type')[0].values, { post: 2, get: 4 })
})

test('màu đi theo khóa, lọc bớt khóa không làm khóa còn lại đổi màu', () => {
  const palette = ['green', 'grey', 'blue']
  const order = ['old', 'new']
  assert.deepEqual(assignColors(['old', 'new'], order, palette), { old: 'green', new: 'grey' })
  assert.deepEqual(assignColors(['new'], order, palette), { new: 'grey' })
})

test('CSV mỗi mốc × khóa có yêu cầu một dòng, chặn công thức Excel trong tên khóa', () => {
  const u = usage('hour', [{ start: '2026-12-24T09:00:00+07:00', by_key: { a: 3, b: 0 }, by_endpoint: {} }])
  assert.equal(csvOf(u, { a: '=evil' }), 'Mốc thời gian,Khóa,Số yêu cầu\r\n2026-12-24 09:00,\'=evil,3')
})

test('mã theo dõi rút gọn và ngày theo giờ Việt Nam', () => {
  assert.equal(shortId('05c55d20aaaaaaaaaaaaaaaa7e858e93'), '05c55d20…7e858e93')
  assert.equal(formatDate('2026-12-23T18:00:00Z'), '2026-12-24')
  assert.equal(formatDate(null), '—')
})

test('nhật ký: giờ Việt Nam và nghĩa của mã trả về', () => {
  assert.equal(formatTime('2026-12-23T18:05:03.12Z'), '24/12 01:05:03')
  assert.deepEqual([202, 404, 204, 418].map(statusText), ['Đã tiếp nhận', 'Không tìm thấy lượt quét', 'Thành công', 'Lỗi'])
})
