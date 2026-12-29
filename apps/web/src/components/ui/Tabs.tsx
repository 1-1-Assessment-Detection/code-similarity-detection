import { Tabs as RadixTabs } from 'radix-ui'
import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import styles from './Tabs.module.css'

export const Tabs = RadixTabs.Root
export const TabPanel = RadixTabs.Content

type TabListProps = ComponentProps<typeof RadixTabs.List> & { 'aria-label': string }

export function TabList({ className, ...props }: TabListProps) {
  return <RadixTabs.List className={cx(styles.list, className)} {...props} />
}

export function Tab({ className, ...props }: ComponentProps<typeof RadixTabs.Trigger>) {
  return <RadixTabs.Trigger className={cx(styles.tab, className)} {...props} />
}
