export type ZipLanguage = 'python' | 'cpp'
export type ZipSummary = { languages: ZipLanguage[]; submissions: number }

const languages: Record<string, ZipLanguage> = {
  py: 'python',
  cpp: 'cpp',
  cc: 'cpp',
  cxx: 'cpp',
  h: 'cpp',
  hpp: 'cpp',
}

const END_SIGNATURE = 0x06054b50
const ENTRY_SIGNATURE = 0x02014b50
const END_SIZE = 22
const ENTRY_SIZE = 46

/**
 * Đọc mục lục của tệp ZIP để báo lỗi trước khi gửi. Không giải nén.
 * Quy tắc bỏ qua tệp giống ZipReader của backend. Trả về null khi tệp không phải ZIP.
 */
export async function readZip(file: Blob): Promise<ZipSummary | null> {
  const buffer = await file.arrayBuffer()
  const view = new DataView(buffer)
  const decoder = new TextDecoder()

  let end = view.byteLength - END_SIZE
  while (end >= 0 && view.getUint32(end, true) !== END_SIGNATURE) end--
  if (end < 0) return null

  const count = view.getUint16(end + 10, true)
  let offset = view.getUint32(end + 16, true)
  const found = new Set<ZipLanguage>()
  let sources = 0
  let hasTemplate = false

  for (let index = 0; index < count; index++) {
    if (offset + ENTRY_SIZE > end || view.getUint32(offset, true) !== ENTRY_SIGNATURE) return null
    const size = view.getUint32(offset + 24, true)
    const nameLength = view.getUint16(offset + 28, true)
    const path = decoder.decode(new Uint8Array(buffer, offset + ENTRY_SIZE, nameLength))
    offset +=
      ENTRY_SIZE +
      nameLength +
      view.getUint16(offset + 30, true) +
      view.getUint16(offset + 32, true)

    const parts = path.split('/')
    const [, stem, extension] = /^(.*)\.([^.]+)$/.exec(parts.at(-1) ?? '') ?? []
    const language = languages[extension?.toLowerCase() ?? '']
    const hidden = parts[0] === '__MACOSX' || parts.some((part) => part.startsWith('.'))
    if (!language || hidden || size === 0) continue

    found.add(language)
    sources++
    if (stem?.toLowerCase() === 'template') hasTemplate = true
  }
  return { languages: [...found], submissions: hasTemplate ? sources - 1 : sources }
}
