import assert from 'node:assert/strict'
import { test } from 'node:test'
import { dismissToast, getToasts, toast } from './toast.ts'

test('toast: trùng nội dung chỉ hiện một, tối đa 3, tự biến mất', (t) => {
  t.mock.timers.enable({ apis: ['setTimeout'] })
  toast('Lỗi mạng', 'error')
  toast('Lỗi mạng', 'error')
  assert.equal(getToasts().length, 1)
  toast('a'); toast('b'); toast('c')
  assert.deepEqual(getToasts().map((x) => x.text), ['a', 'b', 'c'])
  dismissToast(getToasts()[0].id)
  assert.equal(getToasts()[0].leaving, true)
  t.mock.timers.tick(200)
  assert.deepEqual(getToasts().map((x) => x.text), ['b', 'c'])
  t.mock.timers.tick(2300)
  assert.deepEqual(getToasts().map((x) => x.leaving), [true, true])
  t.mock.timers.tick(200)
  assert.equal(getToasts().length, 0)
})
