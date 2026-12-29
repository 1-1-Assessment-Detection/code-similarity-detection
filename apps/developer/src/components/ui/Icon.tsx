import {
  ArrowLeft,
  BookOpen,
  ChartColumn,
  Check,
  ChevronDown,
  CircleAlert,
  CircleCheck,
  Copy,
  Download,
  KeyRound,
  LogOut,
  Pencil,
  Plus,
  Trash2,
  X,
} from 'lucide-react'

const icons = {
  'arrow-left': ArrowLeft,
  'book-open': BookOpen,
  'chart-column': ChartColumn,
  check: Check,
  'chevron-down': ChevronDown,
  'circle-alert': CircleAlert,
  'circle-check': CircleCheck,
  copy: Copy,
  download: Download,
  'key-round': KeyRound,
  'log-out': LogOut,
  pencil: Pencil,
  plus: Plus,
  'trash-2': Trash2,
  x: X,
} as const

export type IconName = keyof typeof icons

type IconProps = { name: IconName; size?: 16 | 18 | 20 | 24 }

/** Icon chỉ để trang trí. Ý nghĩa phải nằm ở chữ bên cạnh hoặc aria-label của nút. */
export function Icon({ name, size = 18 }: IconProps) {
  const Glyph = icons[name]
  return <Glyph size={size} strokeWidth={1.75} absoluteStrokeWidth aria-hidden />
}
