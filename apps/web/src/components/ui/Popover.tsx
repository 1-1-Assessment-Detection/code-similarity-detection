import { Popover as RadixPopover } from 'radix-ui'
import type { ComponentProps } from 'react'
import { cx } from '../../lib/cx'
import menuStyles from './Menu.module.css'

export const Popover = RadixPopover.Root
export const PopoverTrigger = RadixPopover.Trigger

/** Khung nổi tự do, cùng kiểu với danh sách của Select. */
export function PopoverContent({
  className,
  ...props
}: ComponentProps<typeof RadixPopover.Content>) {
  return (
    <RadixPopover.Portal>
      <RadixPopover.Content
        sideOffset={4}
        align="start"
        className={cx(menuStyles.panel, className)}
        {...props}
      />
    </RadixPopover.Portal>
  )
}
