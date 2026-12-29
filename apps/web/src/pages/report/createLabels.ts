import { shortenNames, type Submission } from '../../lib/report'

/** Cách hiện tên bài: tên rút gọn, hoặc "Bài 07" khi đang ẩn tên. */
export function createLabels(submissions: Submission[], skipped: string[], hideNames: boolean) {
  const short = shortenNames([...submissions.map((item) => item.name), ...skipped])
  const digits = Math.max(2, String(submissions.length).length)
  const anonymous = new Map(
    submissions.map((item) => [item.name, `Bài ${String(item.number).padStart(digits, '0')}`]),
  )
  const label = (name: string) =>
    hideNames ? (anonymous.get(name) ?? 'Bài ẩn tên') : (short.get(name) ?? name)

  // Tên dài thay trước, để "SV1" không ăn mất một phần của "SV12".
  const replacements = [...short]
    .flatMap(([name, shortName]) => [name, shortName].map((from) => [from, label(name)] as const))
    .sort(([x], [y]) => y.length - x.length)

  return {
    label,
    maskText: (text: string) =>
      hideNames ? replacements.reduce((result, [from, to]) => result.replaceAll(from, to), text) : text,
  }
}
