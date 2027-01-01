import {
  ArrowLeft,
  Check,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  CircleAlert,
  CircleCheck,
  Clock,
  Cloud,
  Download,
  KeyRound,
  LoaderCircle,
  RotateCcw,
  Search,
  Server,
  TriangleAlert,
  Upload,
  Users,
  X,
  createLucideIcon,
} from 'lucide-react'
import { cx } from '../../lib/cx'
import styles from './Icon.module.css'

// Bản pause trong Figma có hai thanh hẹp hơn bản hiện tại của Lucide.
const Pause = createLucideIcon('pause', [
  ['rect', { x: '14', y: '4', width: '4', height: '16', rx: '1', key: 'right' }],
  ['rect', { x: '6', y: '4', width: '4', height: '16', rx: '1', key: 'left' }],
])

const icons = {
  'arrow-left': ArrowLeft,
  check: Check,
  'chevron-down': ChevronDown,
  'chevron-left': ChevronLeft,
  'chevron-right': ChevronRight,
  'chevrons-left': ChevronsLeft,
  'chevrons-right': ChevronsRight,
  'circle-alert': CircleAlert,
  'circle-check': CircleCheck,
  clock: Clock,
  cloud: Cloud,
  download: Download,
  'key-round': KeyRound,
  'loader-circle': LoaderCircle,
  pause: Pause,
  'rotate-ccw': RotateCcw,
  search: Search,
  server: Server,
  'triangle-alert': TriangleAlert,
  upload: Upload,
  users: Users,
  x: X,
} as const

export type IconName = keyof typeof icons

// Hai icon này trong Figma vẽ nét 2px, các icon còn lại 1,75px.
const boldIcons: IconName[] = ['pause', 'rotate-ccw']

type IconProps = {
  name: IconName
  size?: 14 | 16 | 18 | 20 | 24
  /** Nét co theo cỡ icon. Mặc định nét không đổi khi icon nhỏ lại. */
  thin?: boolean
}

/** Icon chỉ để trang trí. Ý nghĩa phải nằm ở chữ bên cạnh hoặc aria-label của nút. */
export function Icon({ name, size = 18, thin = false }: IconProps) {
  const Glyph = icons[name]
  return (
    <Glyph
      size={size}
      strokeWidth={boldIcons.includes(name) ? 2 : 1.75}
      absoluteStrokeWidth={!thin}
      aria-hidden
      className={cx(name === 'loader-circle' && styles.spin)}
    />
  )
}
