import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import styles from './Bevel.module.css'

type BevelProps = ComponentProps<'div'> & { tone?: 'default' | 'error' | 'code' }

/** Khung vát góc trên trái và dưới phải. */
export function Bevel({ tone = 'default', className, children, ...props }: BevelProps) {
  return (
    <div className={cx(styles.bevel, styles[tone], className)} {...props}>
      {children}
    </div>
  )
}
