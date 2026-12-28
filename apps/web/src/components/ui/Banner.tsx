import type { ReactNode } from 'react'
import { cx } from '../../lib/cx'
import styles from './Banner.module.css'
import { Icon, type IconName } from './Icon'

type BannerTone = 'success' | 'progress' | 'error' | 'info'

const icons: Record<BannerTone, IconName> = {
  success: 'circle-check',
  progress: 'loader-circle',
  error: 'circle-alert',
  info: 'info',
}

/** Thông báo nằm trong nội dung. Thông báo nổi thì dùng Toast. */
export function Banner({ tone, children }: { tone: BannerTone; children: ReactNode }) {
  return (
    <div className={cx(styles.banner, styles[tone])} role={tone === 'error' ? 'alert' : undefined}>
      <Icon name={icons[tone]} size={20} thin />
      <p>{children}</p>
    </div>
  )
}
