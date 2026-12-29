export type UsageSeries = { id: string; name: string }
/** `requests` xếp cùng thứ tự với `series`. */
export type UsageHour = { hour: number; requests: number[] }
export type EndpointUsage = {
  endpoint: string
  requests: number
  succeeded: number
  failed: number
}

// Trang Mức dùng vẫn là dữ liệu giả, nên tên khóa ở đây không liên quan tới khóa thật.
export const mockUsage = {
  keys: [
    { id: 'production', name: 'nhom-1.2-production' },
    { id: 'test', name: 'nhom-1.2-test' },
    { id: 'demo', name: 'demo-noi-bo' },
  ],
  totals: [
    { label: 'Yêu cầu API', value: 200, unit: 'yêu cầu' },
    { label: 'Bài nộp đã xử lý', value: 486, unit: 'bài' },
    { label: 'Token AI', value: 96420, unit: 'token' },
  ],
  series: [
    { id: 'production', name: 'nhom-1.2-production' },
    { id: 'test', name: 'nhom-1.2-test' },
  ] satisfies UsageSeries[],
  /** Giờ không có trong danh sách là giờ không có yêu cầu nào. */
  hours: [
    { hour: 7, requests: [6, 0] },
    { hour: 8, requests: [14, 0] },
    { hour: 9, requests: [22, 6] },
    { hour: 10, requests: [26, 8] },
    { hour: 11, requests: [18, 0] },
    { hour: 13, requests: [12, 0] },
    { hour: 14, requests: [24, 12] },
    { hour: 15, requests: [20, 10] },
    { hour: 16, requests: [9, 5] },
    { hour: 20, requests: [8, 0] },
  ] satisfies UsageHour[],
  endpoints: [
    { endpoint: 'POST /api/v1/similarity/scans', requests: 18, succeeded: 17, failed: 1 },
    {
      endpoint: 'GET /api/v1/similarity/scans/{scan_id}',
      requests: 182,
      succeeded: 180,
      failed: 2,
    },
  ] satisfies EndpointUsage[],
}
