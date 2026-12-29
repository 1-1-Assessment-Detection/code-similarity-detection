import type { ComponentProps } from 'react'
import { Link, type LinkProps } from 'react-router'
import styles from './Segments.module.css'

/** Hàng nút chuyển trên nền xám ("Chuyển tab" trong Figma). */
export function SegmentGroup(props: ComponentProps<'div'>) {
  return <div className={styles.group} {...props} />
}

type SegmentProps = Omit<ComponentProps<'button'>, 'aria-pressed'> & { active: boolean }

export function Segment({ active, ...props }: SegmentProps) {
  return <button type="button" className={styles.segment} aria-pressed={active} {...props} />
}

type SegmentLinkProps = LinkProps & { active: boolean }

/** Dùng khi bấm vào là nhảy tới một mục trong trang. */
export function SegmentLink({ active, ...props }: SegmentLinkProps) {
  return (
    <Link className={styles.segment} aria-current={active ? 'location' : undefined} {...props} />
  )
}
