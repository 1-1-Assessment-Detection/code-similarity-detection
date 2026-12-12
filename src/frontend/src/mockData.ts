// Dữ liệu mẫu theo đúng cấu trúc API, dùng tạm cho đến khi nối backend.
export type Risk = 'low' | 'medium' | 'high'

export interface RecentScan {
  scanId: string
  assignmentId: string
  language: string
  status: 'Hoàn tất'
  total: number
  createdAt: string
}

export interface PairResult {
  a: { studentId: string; submissionId: string }
  b: { studentId: string; submissionId: string }
  similarity: number
  risk: Risk
  aiExplanation: string | null
}

export const recentScans: RecentScan[] = [
  { scanId: 'scan_2026_001', assignmentId: 'BTGK', language: 'Python', status: 'Hoàn tất', total: 10, createdAt: '13:42 10/12/2026' },
]

const p = (n: number) => ({ studentId: `SV${String(n).padStart(2, '0')}`, submissionId: `sub_${String(n).padStart(3, '0')}` })

export const pairs: PairResult[] = [
  { a: p(1), b: p(14), similarity: 86.5, risk: 'high', aiExplanation: 'Cùng định nghĩa hàm tính bình phương ở dòng 3-4; chỉ đổi tên tham số.' },
  { a: p(3), b: p(7), similarity: 78.0, risk: 'high', aiExplanation: 'Cấu trúc vòng lặp và điều kiện giống nhau, đã đổi tên biến.' },
  { a: p(2), b: p(9), similarity: 61.2, risk: 'medium', aiExplanation: 'Một hàm phụ giống nhau, phần xử lý chính viết khác.' },
  { a: p(5), b: p(11), similarity: 54.7, risk: 'medium', aiExplanation: 'Cùng dùng thuật toán sắp xếp phổ biến, cách tổ chức có phần giống.' },
  { a: p(4), b: p(8), similarity: 32.4, risk: 'low', aiExplanation: null },
  { a: p(6), b: p(10), similarity: 30.1, risk: 'low', aiExplanation: null },
]
