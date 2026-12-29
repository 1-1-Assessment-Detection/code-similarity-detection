import { Link } from 'react-router'
import type { Column } from '../../components/ui/Table'
import styles from './Report.module.css'

/**
 * Cho bấm cả dòng: cột chưa có link ở tên bài được phủ thêm một link kín ô.
 * Dùng cùng class `rowLinks` trên khung bảng. Bàn phím và trình đọc màn hình chỉ dùng link ở tên bài.
 */
export function linkRows<Row>(columns: Column<Row>[], to: (row: Row) => string, nameKeys: string[]): Column<Row>[] {
  return columns.map((column) =>
    nameKeys.includes(column.key)
      ? column
      : {
          ...column,
          cell: (row) => (
            <>
              {column.cell(row)}
              <Link to={to(row)} className={styles.cellLink} tabIndex={-1} aria-hidden="true" />
            </>
          ),
        },
  )
}
