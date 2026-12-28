import {
  Activity,
  ArrowDown,
  ArrowLeft,
  ArrowLeftRight,
  ArrowRight,
  BookOpen,
  ChartColumn,
  ChartSpline,
  Check,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronsLeft,
  ChevronsRight,
  ChevronUp,
  CircleAlert,
  CircleCheck,
  Clock,
  Copy,
  createLucideIcon,
  Download,
  EqualApproximately,
  Eye,
  FileArchive,
  FileCode,
  FolderSearch,
  Info,
  KeyRound,
  ListOrdered,
  LoaderCircle,
  LogOut,
  Mail,
  Menu,
  PanelLeft,
  Pause,
  Pencil,
  Plus,
  RotateCcw,
  Search,
  Settings,
  Share2,
  Sparkles,
  Tag,
  Trash2,
  TriangleAlert,
  Upload,
  Users,
  Waypoints,
  X,
} from 'lucide-react'
import { cx } from '../../lib/cx'
import styles from './Icon.module.css'

// lucide-react không còn icon GitHub, hình lấy từ Figma (node 189:30369).
const Github = createLucideIcon('github', [
  [
    'path',
    {
      d: 'M15 22V18C15.1392 16.7473 14.78 15.4901 14 14.5C17 14.5 20 12.5 20 9C20.08 7.75 19.73 6.52 19 5.5C19.28 4.35 19.28 3.15 19 2C19 2 18 2 16 3.5C13.36 3 10.64 3 8 3.5C6 2 5 2 5 2C4.7 3.15 4.7 4.35 5 5.5C4.27191 6.51588 3.91851 7.75279 4 9C4 12.5 7 14.5 10 14.5C9.61 14.99 9.32 15.55 9.15 16.15C8.98 16.75 8.93 17.38 9 18V22',
      key: 'body',
    },
  ],
  ['path', { d: 'M9 18C4.49 20 4 16 2 16', key: 'tail' }],
])

const icons = {
  activity: Activity,
  'arrow-down': ArrowDown,
  'arrow-left': ArrowLeft,
  'arrow-left-right': ArrowLeftRight,
  'arrow-right': ArrowRight,
  'book-open': BookOpen,
  'chart-column': ChartColumn,
  'chart-spline': ChartSpline,
  check: Check,
  'chevron-down': ChevronDown,
  'chevron-left': ChevronLeft,
  'chevron-right': ChevronRight,
  'chevron-up': ChevronUp,
  'chevrons-left': ChevronsLeft,
  'chevrons-right': ChevronsRight,
  'circle-alert': CircleAlert,
  'circle-check': CircleCheck,
  clock: Clock,
  copy: Copy,
  download: Download,
  'equal-approximately': EqualApproximately,
  eye: Eye,
  'file-archive': FileArchive,
  'file-code': FileCode,
  'folder-search': FolderSearch,
  github: Github,
  info: Info,
  'key-round': KeyRound,
  'list-ordered': ListOrdered,
  'loader-circle': LoaderCircle,
  'log-out': LogOut,
  mail: Mail,
  menu: Menu,
  'panel-left': PanelLeft,
  pause: Pause,
  pencil: Pencil,
  plus: Plus,
  'rotate-ccw': RotateCcw,
  search: Search,
  settings: Settings,
  'share-2': Share2,
  sparkles: Sparkles,
  tag: Tag,
  'trash-2': Trash2,
  'triangle-alert': TriangleAlert,
  upload: Upload,
  users: Users,
  waypoints: Waypoints,
  x: X,
} as const

export type IconName = keyof typeof icons

export const iconNames = Object.keys(icons) as IconName[]

type IconProps = {
  name: IconName
  size?: 14 | 16 | 18 | 20 | 24 | 28 | 32
  /** Nét co theo cỡ icon. Mặc định nét luôn dày 1,75px. */
  thin?: boolean
  className?: string
}

/** Icon chỉ để trang trí. Ý nghĩa phải nằm ở chữ bên cạnh hoặc aria-label của nút. */
export function Icon({ name, size = 18, thin = false, className }: IconProps) {
  const Glyph = icons[name]
  return (
    <Glyph
      size={size}
      strokeWidth={1.75}
      absoluteStrokeWidth={!thin}
      aria-hidden
      className={cx(name === 'loader-circle' && styles.spin, className)}
    />
  )
}
