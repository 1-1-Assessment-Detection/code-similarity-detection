import { PageButton } from '../ui/PageButton'
import { PageSizeSelect, type PageSize } from '../ui/PageSizeSelect'
import styles from './Pagination.module.css'

export type PaginationProps = {
  /** Bắt đầu từ 1. */
  page: number
  pageSize: PageSize
  total: number
  onPageChange: (page: number) => void
  onPageSizeChange: (size: PageSize) => void
}

export function Pagination({
  page,
  pageSize,
  total,
  onPageChange,
  onPageSizeChange,
}: PaginationProps) {
  const size = pageSize === 'all' ? Math.max(total, 1) : pageSize
  const pageCount = Math.max(Math.ceil(total / size), 1)
  const from = total === 0 ? 0 : (page - 1) * size + 1
  const to = Math.min(page * size, total)
  const isFirst = page <= 1
  const isLast = page >= pageCount

  return (
    <div className={styles.container}>
      <nav className={styles.pagination} aria-label="Phân trang">
        <div className={styles.size}>
          <span>Mỗi trang</span>
          <PageSizeSelect value={pageSize} onValueChange={onPageSizeChange} />
        </div>
        <p className={styles.range}>
          {from}–{to} trong {total}
        </p>
        <div className={styles.pages}>
          <PageButton icon="chevrons-left" label="Trang đầu" disabled={isFirst} onClick={() => onPageChange(1)} />
          <PageButton icon="chevron-left" label="Trang trước" disabled={isFirst} onClick={() => onPageChange(page - 1)} />
          <p className={styles.current} aria-live="polite">
            {page} / {pageCount}
          </p>
          <PageButton icon="chevron-right" label="Trang sau" disabled={isLast} onClick={() => onPageChange(page + 1)} />
          <PageButton icon="chevrons-right" label="Trang cuối" disabled={isLast} onClick={() => onPageChange(pageCount)} />
        </div>
      </nav>
    </div>
  )
}
