import { useState } from 'react'
import type { ScanLanguage } from '../../components/blocks/ScanCard'
import { formatSize } from '../../lib/format'
import { readZip, type ZipSummary } from '../../lib/zip'

const MAX_BYTES = 20 * 1024 * 1024
const languageNames = { python: 'Python', cpp: 'C++' }

type Checked = { file: File; zip: ZipSummary | null }
type FileError = { title: string; description: string }

function findError({ file, zip }: Checked, language: ScanLanguage): FileError | undefined {
  if (file.size > MAX_BYTES) {
    return {
      title: `Tệp nặng ${formatSize(file.size)}, vượt quá giới hạn 20 MB`,
      description: 'Bỏ bớt tệp không phải mã nguồn khỏi ZIP rồi chọn lại.',
    }
  }
  if (!zip) {
    return {
      title: 'Không đọc được tệp ZIP',
      description: 'Tệp bị hỏng hoặc không phải ZIP. Nén lại rồi chọn tệp khác.',
    }
  }
  if (zip.languages.length === 0) {
    return {
      title: 'ZIP không có tệp mã nguồn',
      description: 'Cần tệp .py, .cpp, .cc hoặc .h. Kiểm tra lại nội dung ZIP.',
    }
  }
  if (zip.languages.length > 1) {
    return {
      title: 'ZIP có cả Python và C++',
      description: 'Mỗi lần chỉ quét một ngôn ngữ. Tách thành hai tệp ZIP rồi chọn lại.',
    }
  }
  if (language !== 'auto' && !zip.languages.includes(language)) {
    const name = languageNames[language]
    return {
      title: `ZIP không có tệp ${name}`,
      description: `Bạn đang chọn ${name}. Đổi ngôn ngữ hoặc chọn tệp khác.`,
    }
  }
}

/** Tệp đang chọn và lỗi tìm được trước khi gửi. Lỗi tính lại khi đổi ngôn ngữ. */
export function useScanFile(language: ScanLanguage) {
  const [checked, setChecked] = useState<Checked>()

  return {
    file: checked?.file,
    submissions: checked?.zip?.submissions ?? 0,
    error: checked && findError(checked, language),
    async select(file: File) {
      const tooLarge = file.size > MAX_BYTES
      setChecked({ file, zip: tooLarge ? null : await readZip(file).catch(() => null) })
    },
    clear: () => setChecked(undefined),
  }
}
