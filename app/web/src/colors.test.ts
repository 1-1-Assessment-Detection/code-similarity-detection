import assert from 'node:assert/strict'
import { test } from 'node:test'
import { assignColors } from './colors.ts'

const P = ['g', 'x', 'b', 'o', 'p']

test('màu theo vị trí cố định của khóa, không theo số khóa đang hiện', () => {
  assert.deepEqual(assignColors(['c'], ['a', 'b', 'c'], P), { c: 'b' })
  assert.deepEqual(assignColors(['a', 'c'], ['a', 'b', 'c'], P), { a: 'g', c: 'b' })
})

test('tạo khóa mới (thêm cuối danh sách) không đổi màu khóa cũ, kể cả khóa đã thu hồi', () => {
  const before = assignColors(['a', 'r'], ['a', 'r', 'b'], P)
  const after = assignColors(['a', 'r', 'n'], ['a', 'r', 'b', 'n'], P)
  assert.equal(after.r, before.r)
  assert.equal(after.a, before.a)
})

test('vị trí vượt bảng màu lấy màu còn trống, không trùng màu', () => {
  assert.deepEqual(assignColors(['a', 'f'], ['a', 'b', 'c', 'd', 'e', 'f'], P), { a: 'g', f: 'x' })
})
