import type { CSSProperties, ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './Table.module.css'

export type Column<Row> = {
  key: string
  header: string
  /** Tiêu đề không hiện ra màn hình, chỉ đọc cho trình đọc màn hình. */
  headerHidden?: boolean
  /** Bề rộng nội dung cột. Bỏ trống để cột tự giãn hết chỗ còn lại. */
  width?: number
  align?: 'start' | 'end'
  /** Lùi vào 16px, dùng cho cột đứng sau cột canh phải. */
  indent?: boolean
  /** Bề rộng thanh xám lúc đang tải. */
  bone: string
  cell: (row: Row) => ReactNode
}

type TableProps<Row> = {
  caption: string
  columns: Column<Row>[]
  rows: Row[]
  rowKey: (row: Row) => string
  /** Hẹp hơn mức này thì bảng cuộn ngang thay vì bóp chữ. */
  minWidth?: number
}

const columnGap = 16

export function Table<Row>({ caption, columns, rows, rowKey, minWidth }: TableProps<Row>) {
  const cellClass = (column: Column<Row>) =>
    cx(column.align === 'end' && styles.end, column.indent && styles.indent)

  return (
    <div className={styles.scroller}>
      <table className={styles.table} style={{ minWidth }}>
        <caption className="visually-hidden">{caption}</caption>
        <colgroup>
          {columns.map(({ key, width }, index) => (
            <col
              key={key}
              style={{ width: width && index < columns.length - 1 ? width + columnGap : width }}
            />
          ))}
        </colgroup>
        <thead>
          <tr>
            {columns.map((column) => (
              <th key={column.key} scope="col" className={cellClass(column)}>
                {column.headerHidden ? (
                  <span className="visually-hidden">{column.header}</span>
                ) : (
                  column.header
                )}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={rowKey(row)}>
              {columns.map((column) => (
                <td key={column.key} className={cellClass(column)}>
                  {column.cell(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

type TableSkeletonProps<Row> = {
  caption: string
  columns: Column<Row>[]
  rowCount: number
  minWidth?: number
}

/** Bảng lúc đang tải: giữ tiêu đề cột, thay nội dung bằng thanh xám. */
export function TableSkeleton<Row>({ columns, rowCount, ...props }: TableSkeletonProps<Row>) {
  return (
    <div aria-busy>
      <Table
        columns={columns.map((column) => ({
          ...column,
          cell: () => (
            <div className={styles.bone} style={{ '--bone-width': column.bone } as CSSProperties} />
          ),
        }))}
        rows={Array.from({ length: rowCount }, (_, index) => index)}
        rowKey={String}
        {...props}
      />
    </div>
  )
}

type CellTextProps = {
  main: ReactNode
  sub?: ReactNode
  /** Dòng chính in đậm, dùng cho tên. */
  strong?: boolean
  /** Dòng phụ dùng phông mã. */
  mono?: boolean
  /** Dòng phụ sát dòng chính. */
  tight?: boolean
}

/** Ô có hai dòng. Chữ dài quá thì cắt bằng dấu ba chấm. */
export function CellText({ main, sub, strong, mono, tight }: CellTextProps) {
  return (
    <div className={cx(styles.lines, tight && styles.tight)}>
      <div className={cx(styles.main, strong && styles.strong)}>{main}</div>
      {sub && <div className={cx(styles.sub, mono && styles.mono)}>{sub}</div>}
    </div>
  )
}
