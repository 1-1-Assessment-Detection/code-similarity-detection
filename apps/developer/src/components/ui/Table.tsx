import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './Table.module.css'

export type Column<Row> = {
  key: string
  header: string
  /** Bề rộng nội dung cột. Bỏ trống để cột tự giãn hết chỗ còn lại. */
  width?: number
  align?: 'start' | 'end'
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
              <th key={column.key} scope="col" className={cx(column.align === 'end' && styles.end)}>
                {column.header}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={rowKey(row)}>
              {columns.map((column) => (
                <td key={column.key} className={cx(column.align === 'end' && styles.end)}>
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
