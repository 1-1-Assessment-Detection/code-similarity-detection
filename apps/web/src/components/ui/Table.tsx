import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import { Icon } from './Icon'
import styles from './Table.module.css'

export type Column<Row> = {
  key: string
  /** Để trống thì cột vẫn cần `label` cho trình đọc màn hình. */
  header: string
  label?: string
  /** Bỏ trống để cột tự giãn hết chỗ còn lại. */
  width?: number
  align?: 'start' | 'end'
  sorted?: 'ascending' | 'descending'
  cell: (row: Row) => ReactNode
}

type TableProps<Row> = {
  caption: string
  columns: Column<Row>[]
  rows: Row[]
  rowKey: (row: Row) => string
  /** list: có lề hai bên. plain: sát lề. summary: bảng tóm tắt, không kẻ dưới tiêu đề. */
  variant?: 'list' | 'plain' | 'summary'
  rowSize?: 'xs' | 'sm' | 'md' | 'lg' | 'text'
  /** Hẹp hơn mức này thì bảng cuộn ngang thay vì bóp chữ. */
  minWidth?: number
}

export function Table<Row>({
  caption,
  columns,
  rows,
  rowKey,
  variant = 'list',
  rowSize = 'md',
  minWidth,
}: TableProps<Row>) {
  return (
    <div className={styles.scroller}>
      <table className={cx(styles.table, styles[variant], styles[rowSize])} style={{ minWidth }}>
        <caption className="visually-hidden">{caption}</caption>
        <colgroup>
          {columns.map((column) => (
            <col key={column.key} style={{ width: column.width }} />
          ))}
        </colgroup>
        <thead>
          <tr>
            {columns.map((column) => (
              <th
                key={column.key}
                scope="col"
                aria-label={column.header ? undefined : column.label}
                aria-sort={column.sorted}
                className={cx(column.align === 'end' && styles.end)}
              >
                {column.sorted ? (
                  <span className={styles.sorted}>
                    {column.header}
                    <span className={cx(column.sorted === 'ascending' && styles.ascending)}>
                      <Icon name="arrow-down" size={14} thin />
                    </span>
                  </span>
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
