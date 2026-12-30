import type { ComponentProps } from 'react'
import { Link, type LinkProps } from 'react-router'
import styles from './Segments.module.css'

/** Hàng thẻ chuyển ("Thẻ chuyển" trong Figma). */
export function SegmentGroup(props: ComponentProps<'nav'>) {
  return <nav className={styles.group} {...props} />
}

type SegmentLinkProps = LinkProps & { active: boolean }

export function SegmentLink({ active, ...props }: SegmentLinkProps) {
  return <Link className={styles.segment} aria-current={active ? 'page' : undefined} {...props} />
}
