import assert from 'node:assert/strict'
import { test } from 'node:test'
import { formatDate, formatNumber, shortId } from './format.ts'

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
