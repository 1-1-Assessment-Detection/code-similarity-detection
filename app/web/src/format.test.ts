import assert from 'node:assert/strict'
import { test } from 'node:test'
import { fieldsOf, formatDate, formatNumber, shortId, toCsv } from './format.ts'
import type { Usage } from './api.ts'

test('shortId giữ 8 ký tự đầu và 8 ký tự cuối', () => {
  assert.equal(shortId('05c55d20aaaaaaaaaaaaaaaa7e858e93'), '05c55d20…7e858e93')
})

test('formatNumber dùng dấu chấm ngăn hàng nghìn', () => {
  assert.equal(formatNumber(96420), '96.420')
  assert.equal(formatNumber(200), '200')
})

test('formatDate theo giờ Việt Nam, null thành gạch ngang', () => {
  assert.equal(formatDate('2026-12-23T18:00:00Z'), '2026-12-24')
  assert.equal(formatDate('2026-12-23T16:59:00Z'), '2026-12-23')
  assert.equal(formatDate(null), '—')
})

test('toCsv mỗi mốc × khóa một dòng, bọc ngoặc kép giá trị có dấu phẩy', () => {
  const usage = {
    range: 'today', bucket: 'hour',
    totals: { requests: 3, submissions_processed: 0, ai_tokens: 0 },
    keys: [{ id: 'A', name: 'nhom-1.2, prod', revoked: false }],
    series: [
      { start: '2026-12-24T05:00:00+07:00', by_key: {}, by_endpoint: {} },
      { start: '2026-12-24T06:00:00+07:00', by_key: { A: 3 }, by_endpoint: {} },
    ],
    endpoints: [],
  } as const
  assert.equal(
    toCsv(usage as unknown as Usage, { A: 'nhom-1.2, prod' }),
    'Mốc thời gian,Khóa,Số yêu cầu\n2026-12-24 06:00,"nhom-1.2, prod",3',
  )
})

test('fieldsOf đọc trường từ schema, mảng ghi kiểu[], cho phép null thì không bắt buộc', () => {
  const openapi = { components: { schemas: { CreateScanRequest: {
    required: ['language', 'template_code'],
    properties: {
      language: { type: 'string' },
      template_code: { type: ['null', 'string'] },
      submissions: { type: 'array', items: { type: 'object' } },
    },
  } } } }
  assert.deepEqual(fieldsOf(openapi, 'CreateScanRequest'), [
    { name: 'language', type: 'string', required: true },
    { name: 'template_code', type: 'string', required: false },
    { name: 'submissions', type: 'object[]', required: false },
  ])
})

test('toCsv chặn tên khóa bị Excel hiểu là công thức', () => {
  const usage = {
    range: 'today', bucket: 'hour',
    totals: { requests: 3, submissions_processed: 0, ai_tokens: 0 },
    keys: [],
    series: [{ start: '2026-12-24T06:00:00+07:00', by_key: { A: 3, B: 1 }, by_endpoint: {} }],
    endpoints: [],
  }
  assert.equal(
    toCsv(usage as unknown as Usage, { A: '=1+1', B: 'a\rb' }),
    'Mốc thời gian,Khóa,Số yêu cầu\n2026-12-24 06:00,\'=1+1,3\n2026-12-24 06:00,"a\rb",1',
  )
})
