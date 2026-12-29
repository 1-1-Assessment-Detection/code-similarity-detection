import { createContext, use } from 'react'
import type { Cluster, Report, Submission } from '../../lib/report'
import type { Scan } from '../../lib/scans'

export type ReportValue = {
  scan: Scan
  report: Report
  clusters: Cluster[]
  clusterOf: (submission: Submission) => Cluster | undefined
  threshold: number
  setThreshold: (threshold: number) => void
  /** Tên hiển thị của bài, hoặc mã ẩn danh khi đang ẩn tên. */
  label: (name: string) => string
  /** Che tên bài xuất hiện trong câu chữ của AI khi đang ẩn tên. */
  maskText: (text: string) => string
  paths: {
    submission: (submission: Submission) => string
    cluster: (cluster: Cluster) => string
    compare: (a: Submission, b: Submission) => string
    page: (page: 'submissions' | 'clusters' | 'graph' | 'pairs') => string
  }
}

export const ReportContext = createContext<ReportValue | null>(null)

export function useReport() {
  const report = use(ReportContext)
  if (!report) throw new Error('useReport phải nằm trong ReportLayout')
  return report
}
