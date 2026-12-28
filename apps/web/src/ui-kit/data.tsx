import type { HistoryItem } from '../components/blocks/ScanHistory'
import { RiskBadge, SimilarityScore, SubmissionChip, type RiskLevel } from '../components/ui/Badges'
import { IconButton } from '../components/ui/IconButton'
import type { Column } from '../components/ui/Table'
import styles from './UiKit.module.css'

export const languages = [
  { value: 'auto', label: 'Tự động' },
  { value: 'python', label: 'Python' },
  { value: 'cpp', label: 'C++' },
]

export const times = [
  { value: 'today', label: 'Hôm nay' },
  { value: 'week', label: '7 ngày qua' },
]

const history: [string, string, HistoryItem['state']?][] = [
  ['BT02-LichSuDuyetWeb', '09:42 27/12/2026'],
  ['BT01-QuickSort', '16:05 20/12/2026'],
  ['BT01-QuickSort-NhomB', '15:51 20/12/2026', 'failed'],
  ['TH03-DuyetDoThi', '10:18 12/12/2026'],
  ['BT00-HelloWorld', '08:30 05/12/2026'],
  ['TH01-VongLap', '15:40 14/11/2026'],
  ['BT00-BienVaKieu', '10:05 07/11/2026'],
  ['OOP-QuanLySinhVien', '16:50 31/10/2026'],
  ['CTDL-NganXep', '08:45 24/10/2026'],
  ['CTDL-HangDoi', '13:30 17/10/2026'],
]

export const historyItems: HistoryItem[] = history.map(([name, time, state = 'done']) => ({
  id: name,
  name,
  time,
  state,
}))

/** Dữ liệu mẫu cho mọi bảng trong Figma, mỗi bảng chỉ dùng vài trường. */
export type Row = {
  id: string
  name: string
  other: string
  members: string[]
  score: number
  level: RiskLevel
}

export const rows: Row[] = [
  { id: '1', name: 'SV07', other: 'SV19', members: ['SV07', 'SV19', 'SV22'], score: 1, level: 'critical' },
  { id: '2', name: 'SV05', other: 'SV16', members: ['SV05', 'SV16'], score: 0.731, level: 'high' },
]

type Cell = Column<Row>['cell']

const strong = (text: string) => <span className={styles.strong}>{text}</span>
const soft = (text: string) => <span className={styles.soft}>{text}</span>
const link = (text: string) => <a href="#bang" className={styles.link}>{text}</a>
const name: Cell = (row) => strong(row.name)
const risk: Cell = (row) => <RiskBadge level={row.level} />
const score: Cell = (row) => <SimilarityScore value={row.score} level={row.level} />
const members: Cell = (row) => (
  <span className={styles.members}>
    {row.members.map((code) => (
      <SubmissionChip key={code} code={code} />
    ))}
  </span>
)

type TableCase = {
  title: string
  variant: 'list' | 'plain' | 'summary'
  rowSize: 'xs' | 'sm' | 'md' | 'lg' | 'text'
  minWidth?: number
  columns: Column<Row>[]
}

export const tables: TableCase[] = [
  {
    title: 'Tổng quan · Bài nộp',
    variant: 'summary',
    rowSize: 'sm',
    columns: [
      { key: 'name', header: 'Bài nộp', cell: name },
      {
        key: 'score',
        header: 'Độ giống cao nhất',
        align: 'end',
        cell: (row) => <SimilarityScore variant="pill" value={row.score} level={row.level} />,
      },
    ],
  },
  {
    title: 'Tổng quan · Cluster',
    variant: 'summary',
    rowSize: 'lg',
    columns: [
      { key: 'members', header: 'Bài nộp trong nhóm', cell: members },
      { key: 'risk', header: '', label: 'Mức nghi vấn', width: 120, align: 'end', cell: risk },
    ],
  },
  {
    title: 'Nhận định AI',
    variant: 'list',
    rowSize: 'text',
    minWidth: 640,
    columns: [
      {
        key: 'pair',
        header: 'Hai bài',
        width: 212,
        cell: (row) => (
          <>
            <p className={styles.strong}>
              {row.name} và {row.other}
            </p>
            <p className={styles.label}>{(row.score * 100).toFixed(1).replace('.', ',')}% giống nhau</p>
          </>
        ),
      },
      { key: 'level', header: 'AI đánh giá', width: 116, cell: () => <span className={styles.labelStrong}>Cao</span> },
      {
        key: 'verdict',
        header: 'Nhận định của AI',
        cell: () => 'Hai bài giống nhau từng dòng lệnh, chỉ khác tên lớp, tên biến và chú thích.',
      },
      { key: 'action', header: 'Chi tiết', width: 88, cell: () => link('So sánh') },
    ],
  },
  {
    title: 'Endpoint',
    variant: 'plain',
    rowSize: 'text',
    minWidth: 640,
    columns: [
      { key: 'endpoint', header: 'Endpoint', cell: () => <code className={styles.code}>POST /api/v1/similarity/scans</code> },
      { key: 'requests', header: 'Yêu cầu', width: 136, align: 'end', cell: () => '18' },
      { key: 'success', header: 'Thành công', width: 136, align: 'end', cell: () => '17' },
      { key: 'errors', header: 'Lỗi', width: 100, align: 'end', cell: () => '1' },
    ],
  },
  {
    title: 'Khóa API',
    variant: 'plain',
    rowSize: 'text',
    minWidth: 900,
    columns: [
      { key: 'name', header: 'Tên', cell: () => strong('nhom-1.2-production') },
      { key: 'track', header: 'Mã theo dõi', width: 186, cell: () => <code className={styles.code}>59616426…f693</code> },
      { key: 'key', header: 'Khóa', width: 206, cell: () => <code className={styles.code}>csd-7f3a••••9b2e</code> },
      { key: 'created', header: 'Ngày tạo', width: 116, cell: () => '18/12/2026' },
      { key: 'used', header: 'Dùng lần cuối', width: 126, cell: () => '27/12/2026' },
      {
        key: 'actions',
        header: 'Thao tác',
        width: 76,
        cell: () => (
          <span className={styles.rowActions}>
            <IconButton outlined size="sm" iconSize={16} tone="strong" icon="pencil" label="Sửa tên khóa" />
            <IconButton outlined size="sm" iconSize={16} tone="strong" icon="trash-2" label="Xóa khóa" />
          </span>
        ),
      },
    ],
  },
  {
    title: 'Mã lỗi',
    variant: 'plain',
    rowSize: 'text',
    columns: [
      { key: 'http', header: 'HTTP', cell: () => <code className={styles.code}>400</code> },
      { key: 'meaning', header: 'Ý nghĩa và cách xử lý', cell: () => 'Dữ liệu sai hoặc trùng mã bài. Sửa theo nội dung message' },
    ],
  },
  {
    title: 'Xếp hạng bài nộp',
    variant: 'list',
    rowSize: 'md',
    minWidth: 720,
    columns: [
      { key: 'name', header: 'Bài nộp', cell: name },
      { key: 'score', header: 'Giống cao nhất', width: 256, sorted: 'descending', cell: score },
      { key: 'risk', header: 'Mức nghi vấn', width: 176, cell: risk },
      { key: 'lines', header: 'Số dòng', width: 136, cell: () => soft('29') },
    ],
  },
  {
    title: 'Danh sách cluster',
    variant: 'list',
    rowSize: 'lg',
    minWidth: 760,
    columns: [
      { key: 'members', header: 'Bài nộp trong nhóm', cell: members },
      { key: 'score', header: 'Độ giống trung bình', width: 256, cell: score },
      { key: 'risk', header: 'Mức nghi vấn cao nhất', width: 196, cell: risk },
      { key: 'count', header: 'Số bài', width: 116, sorted: 'descending', cell: (row) => soft(`${row.members.length} bài`) },
    ],
  },
  {
    title: 'Cặp bài nộp',
    variant: 'list',
    rowSize: 'md',
    minWidth: 960,
    columns: [
      { key: 'left', header: 'Bài bên trái', width: 132, cell: name },
      { key: 'right', header: 'Bài bên phải', cell: (row) => strong(row.other) },
      {
        key: 'score',
        header: 'Độ giống',
        width: 192,
        sorted: 'descending',
        cell: (row) => <SimilarityScore variant="bar-short" value={row.score} level={row.level} />,
      },
      { key: 'longest', header: 'Đoạn dài nhất', width: 116, cell: () => soft('29 dòng') },
      { key: 'total', header: 'Tổng trùng khớp', width: 128, cell: () => soft('29 dòng') },
      { key: 'risk', header: 'Mức nghi vấn', width: 116, cell: risk },
      { key: 'ai', header: 'AI đánh giá', width: 112, cell: () => <span className={styles.labelStrong}>Cao</span> },
    ],
  },
  {
    title: 'Bài trong cluster',
    variant: 'list',
    rowSize: 'sm',
    columns: [
      { key: 'name', header: 'Bài nộp', cell: name },
      { key: 'score', header: 'Giống cao nhất', width: 256, sorted: 'descending', cell: score },
      { key: 'lines', header: 'Số dòng', width: 116, cell: () => soft('29') },
    ],
  },
  {
    title: 'So với bài khác',
    variant: 'list',
    rowSize: 'xs',
    minWidth: 640,
    columns: [
      { key: 'name', header: 'Bài nộp', cell: (row) => strong(row.other) },
      { key: 'score', header: 'Độ giống', width: 256, sorted: 'descending', cell: score },
      { key: 'cluster', header: 'Cluster', width: 146, cell: (row) => strong(`Cluster ${row.id}`) },
      { key: 'action', header: '', label: 'Thao tác', width: 96, cell: () => link('So sánh') },
    ],
  },
]
