import { useState } from 'react'
import type { PaginationProps } from '../../components/blocks/Pagination'
import type { PageSize } from '../../components/ui/PageSizeSelect'

/** Chia trang một danh sách đã có đủ trong trình duyệt. */
export function usePagination<T>(rows: T[], initialSize: number) {
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState<PageSize>(initialSize)
  const size = pageSize === 'all' ? Math.max(rows.length, 1) : pageSize
  // Danh sách ngắn lại vì đổi ngưỡng hay tìm kiếm thì lùi về trang cuối còn dữ liệu.
  const current = Math.min(page, Math.max(1, Math.ceil(rows.length / size)))

  const pagination: PaginationProps = {
    page: current,
    pageSize,
    total: rows.length,
    onPageChange: setPage,
    onPageSizeChange: (next) => {
      setPageSize(next)
      setPage(1)
    },
  }
  return { visible: rows.slice((current - 1) * size, current * size), pagination }
}
