import type { Submission } from '../../lib/report'

/** Chia bài theo từng khoảng 10%. Bài 100% nằm ở khoảng cuối. */
export function countByScore(submissions: Submission[], unmatched: number) {
  const counts = Array<number>(10).fill(0)
  counts[0] = unmatched
  for (const { best } of submissions) {
    const index = Math.min(9, Math.floor(best / 10))
    counts[index] = (counts[index] ?? 0) + 1
  }
  return counts
}

export const binTitle = (index: number) =>
  index === 9 ? 'Từ 90% đến 100%' : `Từ ${index * 10}% đến dưới ${(index + 1) * 10}%`
