// Biểu tượng nét mảnh theo Figma (18px, stroke 1.35)
type P = { size?: number }

const Svg = ({ size = 18, children }: P & { children: React.ReactNode }) => (
  <svg width={size} height={size} viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth={1.35}
    strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">{children}</svg>
)

export const ChartIcon = (p: P) => <Svg {...p}><path d="M4 14V9M9 14V4M14 14v-7" /></Svg>
export const KeyIcon = (p: P) => <Svg {...p}><circle cx="6" cy="12" r="3" /><path d="M8.2 9.8 14.5 3.5M12 6l2 2M13.5 4.5 15 6" /></Svg>
export const DocIcon = (p: P) => <Svg {...p}><path d="M4.5 2.5h6l3 3v10h-9z M10.5 2.5v3h3M7 9.5h4M7 12h4" /></Svg>
export const DownIcon = (p: P) => <Svg {...p}><path d="m5.5 7.5 3.5 3.5 3.5-3.5" /></Svg>
export const UpIcon = (p: P) => <Svg {...p}><path d="m5.5 10.5 3.5-3.5 3.5 3.5" /></Svg>
export const SearchIcon = (p: P) => <Svg {...p}><circle cx="8" cy="8" r="4.5" /><path d="m11.5 11.5 3 3" /></Svg>
export const CheckIcon = (p: P) => <Svg {...p}><path d="m4.5 9.5 3 3 6-7" /></Svg>
export const PencilIcon = (p: P) => <Svg {...p}><path d="M11.5 3.5 14.5 6.5 6.5 14.5H3.5v-3z" /></Svg>
export const TrashIcon = (p: P) => <Svg {...p}><path d="M3.5 5h11M7.5 5V3.5h3V5M5 5l.7 9.5h6.6L13 5" /></Svg>
export const CloseIcon = (p: P) => <Svg {...p}><path d="m4.5 4.5 9 9M13.5 4.5l-9 9" /></Svg>
export const CopyIcon = (p: P) => <Svg {...p}><rect x="6" y="6" width="9" height="9" rx="1.5" /><path d="M12 6V4.5A1.5 1.5 0 0 0 10.5 3h-6A1.5 1.5 0 0 0 3 4.5v6A1.5 1.5 0 0 0 4.5 12H6" /></Svg>
