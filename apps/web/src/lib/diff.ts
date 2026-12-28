export type DiffSide = { number: number; text: string; changed: boolean }
/** null là chỗ trống để hai bên thẳng hàng. */
export type DiffRow = { left: DiffSide | null; right: DiffSide | null }

// Bảng so sánh lớn hơn mức này sẽ làm treo trang, khi đó coi cả đoạn giữa là khác nhau.
const MAX_CELLS = 16_000_000

/** So từng dòng của hai bài, xếp phần khác nhau cạnh nhau. */
export function diffLines(left: string[], right: string[]): DiffRow[] {
  let start = 0
  while (start < left.length && start < right.length && left[start] === right[start]) start++
  let endLeft = left.length
  let endRight = right.length
  while (endLeft > start && endRight > start && left[endLeft - 1] === right[endRight - 1]) {
    endLeft--
    endRight--
  }

  const rows: DiffRow[] = []
  let removed: DiffSide[] = []
  let added: DiffSide[] = []
  const side = (lines: string[], index: number, changed: boolean): DiffSide => ({
    number: index + 1,
    text: lines[index] ?? '',
    changed,
  })
  const flush = () => {
    for (let index = 0; index < Math.max(removed.length, added.length); index++) {
      rows.push({ left: removed[index] ?? null, right: added[index] ?? null })
    }
    removed = []
    added = []
  }
  const same = (l: number, r: number) => {
    flush()
    rows.push({ left: side(left, l, false), right: side(right, r, false) })
  }

  for (let index = 0; index < start; index++) same(index, index)

  const height = endLeft - start
  const width = endRight - start
  const cells = (height + 1) * (width + 1)
  // Độ dài phần chung dài nhất tính từ cuối lên.
  const table = cells <= MAX_CELLS ? new Uint16Array(cells) : null
  const at = (l: number, r: number) => table?.[l * (width + 1) + r] ?? 0
  const equal = (l: number, r: number) => left[start + l] === right[start + r]
  if (table) {
    for (let l = height - 1; l >= 0; l--) {
      for (let r = width - 1; r >= 0; r--) {
        table[l * (width + 1) + r] = equal(l, r)
          ? at(l + 1, r + 1) + 1
          : Math.max(at(l + 1, r), at(l, r + 1))
      }
    }
  }

  let l = 0
  let r = 0
  while (l < height || r < width) {
    if (table && l < height && r < width && equal(l, r)) {
      same(start + l++, start + r++)
    } else if (r >= width || (l < height && at(l + 1, r) >= at(l, r + 1))) {
      removed.push(side(left, start + l++, true))
    } else {
      added.push(side(right, start + r++, true))
    }
  }
  flush()

  for (let index = 0; index < left.length - endLeft; index++) same(endLeft + index, endRight + index)
  return rows
}
