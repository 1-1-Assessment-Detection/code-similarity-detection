import { useState, type ReactNode } from 'react'
import { AiVerdict } from '../components/blocks/AiVerdict'
import { PageHeader } from '../components/blocks/PageHeader'
import { Pagination } from '../components/blocks/Pagination'
import {
  ScanProgress,
  ScanUploadForm,
  type ScanLanguage,
  type ScanPhase,
} from '../components/blocks/ScanCard'
import { HistoryRow, ScanHistory } from '../components/blocks/ScanHistory'
import { DevSidebar, ResultSidebar } from '../components/blocks/Sidebars'
import { TopBar } from '../components/blocks/TopBar'
import {
  RiskBadge,
  ScanStatus,
  SimilarityScore,
  StatusChip,
  SubmissionChip,
} from '../components/ui/Badges'
import { Banner } from '../components/ui/Banner'
import { Brand, Logo } from '../components/ui/Brand'
import { Button, ButtonLink } from '../components/ui/Button'
import { Checkbox } from '../components/ui/Checkbox'
import { CodeLine, DiffLine } from '../components/ui/Code'
import { Icon, iconNames } from '../components/ui/Icon'
import { IconButton } from '../components/ui/IconButton'
import { InfoItem, StatCard } from '../components/ui/Info'
import { Input } from '../components/ui/Input'
import { BackLink, Breadcrumb, DevLink, NavItem } from '../components/ui/Links'
import { PageButton } from '../components/ui/PageButton'
import { PageSizeSelect, type PageSize } from '../components/ui/PageSizeSelect'
import { Popover, PopoverContent, PopoverTrigger } from '../components/ui/Popover'
import { ScanStep } from '../components/ui/ScanStep'
import { SearchInput } from '../components/ui/SearchInput'
import { FilterSelect, Select } from '../components/ui/Select'
import { Table } from '../components/ui/Table'
import { Tab, TabList, TabPanel, Tabs } from '../components/ui/Tabs'
import { cx } from '../lib/cx'
import { historyItems, languages, rows, tables, times } from './data'
import styles from './UiKit.module.css'

const noop = () => undefined
const forces = [undefined, 'hover', 'focus'] as const
const user = { name: 'Trần Thu Lan', email: 'lan.tt@example.com' }

function Group({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className={styles.group}>
      <h2>{title}</h2>
      {children}
    </section>
  )
}

type CaseProps = { title: string; node: string; stack?: boolean; children: ReactNode }

function Case({ title, node, stack, children }: CaseProps) {
  return (
    <section className={styles.case} data-node={node}>
      <h3>
        {title} <code>{node}</code>
      </h3>
      <div className={stack ? styles.stack : styles.inline}>{children}</div>
    </section>
  )
}

type FrameProps = { id: string; title: string; width: number; height: number }

function Frame({ id, title, width, height }: FrameProps) {
  return (
    <iframe
      src={`/ui-kit/overlay/${id}`}
      title={title}
      width={width}
      height={height}
      loading="lazy"
      className={styles.frame}
    />
  )
}

const colorGroups = {
  'Khung và nút': ['board-base', 'board-raised', 'board-line', 'board-text', 'board-muted', 'primary-base', 'primary-hover', 'primary-soft', 'primary-on', 'accent-light', 'accent-edge', 'key-face', 'key-edge'],
  'Nền và chữ': ['bg-page', 'bg-surface', 'bg-subtle', 'paper-3', 'line-base', 'line-strong', 'line-control', 'ink-strong', 'ink-base', 'ink-muted'],
  'Đoạn trùng': ['mark-algo', 'mark-ai', 'mark-ai-ink', 'mark-ai-soft'],
  'Khung mã nền tối': ['graphite-base', 'graphite-raised', 'graphite-line', 'graphite-ink', 'graphite-muted', 'graphite-match', 'graphite-added', 'graphite-removed'],
  'Mức nghi vấn': ['risk-critical', 'risk-critical-soft', 'risk-high', 'risk-high-soft', 'risk-high-ink', 'risk-review', 'risk-review-soft', 'risk-review-ink', 'risk-low', 'risk-low-soft'],
  'Thông báo, biểu đồ, ký hiệu': ['toast-success', 'chart-1', 'chart-2', 'glyph-1', 'glyph-2', 'glyph-3', 'glyph-4'],
}

const textStyles = [
  ['Tiêu đề/Trang', 'title-page', true],
  ['Tiêu đề/Mục', 'title-section', true],
  ['Số/Lớn', 'number', true],
  ['Nội dung/Thường', 'body'],
  ['Nội dung/Đậm', 'body-strong'],
  ['Nội dung/Lớn', 'body-lg'],
  ['Nhãn/Vừa', 'label'],
  ['Nhãn/Đậm', 'label-strong'],
  ['Nhãn/Nhỏ', 'caption'],
  ['Nhãn/Nhỏ đậm', 'caption-strong'],
  ['Mã/Thường', 'code'],
  ['Mã/Nhỏ', 'code-sm'],
] as const

function Foundation() {
  return (
    <Group title="Nền tảng">
      <Case title="Logo và thương hiệu" node="199:41490 · 199:54912">
        <Logo alt="CSD" />
        <Brand />
      </Case>
      <Case title="Biểu tượng" node="177:7083">
        {iconNames.map((name) => (
          <span key={name} title={name}>
            <Icon name={name} size={24} />
          </span>
        ))}
      </Case>
      <Case title="Bảng màu" node="177:8201" stack>
        {Object.entries(colorGroups).map(([title, names]) => (
          <div key={title} className={styles.swatches}>
            {names.map((name) => (
              <div key={name} className={styles.swatch}>
                <span style={{ background: `var(--color-${name})` }} />
                {name}
              </div>
            ))}
          </div>
        ))}
      </Case>
      <Case title="Kiểu chữ" node="177:8346" stack>
        {textStyles.map(([title, name, tight]) => (
          <div key={name} className={styles.textStyle}>
            <span>{title}</span>
            <p style={{ font: `var(--text-${name})`, letterSpacing: tight && 'var(--tracking-title)' }}>
              {title.startsWith('Mã')
                ? 'return self.pages[self.current - 1]'
                : 'Tìm đoạn mã giống nhau giữa các bài nộp'}
            </p>
          </div>
        ))}
      </Case>
    </Group>
  )
}

function Controls() {
  const [pageSize, setPageSize] = useState<PageSize>(10)
  return (
    <Group title="Điều khiển">
      <Case title="Nút" node="177:7114" stack>
        {(['primary', 'secondary', 'danger', 'text'] as const).map((variant) => (
          <div key={variant} className={styles.inline}>
            {forces.map((force) => (
              <Button key={force ?? 'default'} variant={variant} data-force={force}>
                Nút
              </Button>
            ))}
            <Button variant={variant} disabled>
              Nút
            </Button>
            <Button variant={variant} icon="plus">
              Nút
            </Button>
          </div>
        ))}
        <div className={styles.inline}>
          <Button variant="success">Xem kết quả</Button>
          <Button variant="text-danger" icon="trash-2">
            Xóa
          </Button>
          <Button size="lg" icon="folder-search">
            Bắt đầu quét
          </Button>
        </div>
      </Case>
      <Case title="Nút biểu tượng" node="176:84540" stack>
        {(
          [
            ['share-2', 'primary', 'Chia sẻ'],
            ['trash-2', 'danger', 'Xóa'],
            ['settings', 'neutral', 'Cài đặt'],
            ['x', 'neutral', 'Đóng'],
          ] as const
        ).map(([icon, tone, label]) => (
          <div key={icon} className={styles.inline}>
            {forces.map((force) => (
              <IconButton key={force ?? 'default'} icon={icon} tone={tone} label={label} data-force={force} />
            ))}
            {tone !== 'neutral' && <IconButton icon={icon} tone={tone} label={label} disabled />}
          </div>
        ))}
      </Case>
      <Case title="Liên kết nhà phát triển" node="182:12402">
        {forces.map((force) => (
          <DevLink key={force ?? 'default'} to="#dev" data-force={force} />
        ))}
      </Case>
      <Case title="Ô nhập" node="177:7163">
        <Input className={styles.field} label="Nhãn" placeholder="Nội dung" />
        <Input className={styles.field} label="Nhãn" defaultValue="Nội dung" data-force="focus" />
        <Input className={styles.field} label="Nhãn" defaultValue="Nội dung" />
        <Input className={styles.field} label="Nhãn" defaultValue="Nội dung" invalid />
        <Input className={styles.field} label="Nhãn" defaultValue="Nội dung" note="Ghi chú" />
        <Input className={styles.field} label="Nhãn" defaultValue="Nội dung" error="Ghi chú" />
      </Case>
      <Case title="Ô chọn" node="182:9111">
        <Select className={styles.field} label="Ngôn ngữ lập trình" options={languages} defaultValue="auto" />
        <Frame id="select" title="Ô chọn đang mở" width={360} height={260} />
      </Case>
      <Case title="Ô tick" node="182:9123" stack>
        <Checkbox>Tôi đồng ý với các điều kiện trên</Checkbox>
        <Checkbox defaultChecked>Tôi đồng ý với các điều kiện trên</Checkbox>
        <Checkbox data-force="focus">Tôi đồng ý với các điều kiện trên</Checkbox>
      </Case>
      <Case title="Ô tìm kiếm" node="193:37181">
        <SearchInput className={styles.search} label="Tìm bài nộp" />
      </Case>
      <Case title="Bộ lọc" node="177:7222">
        {forces.map((force) => (
          <FilterSelect key={force ?? 'default'} label="Thời gian" options={times} defaultValue="today" data-force={force} />
        ))}
        <Frame id="filter" title="Bộ lọc đang mở" width={240} height={180} />
      </Case>
      <Case title="Thẻ chuyển" node="177:7207" stack>
        <Tabs defaultValue="a">
          <TabList aria-label="Ví dụ">
            <Tab value="a">Thẻ</Tab>
            <Tab value="b">Thẻ</Tab>
            <Tab value="c" data-force="hover">
              Thẻ
            </Tab>
            <Tab value="d" data-force="focus">
              Thẻ
            </Tab>
          </TabList>
          {['a', 'b', 'c', 'd'].map((value) => (
            <TabPanel key={value} value={value}>
              Nội dung thẻ {value.toUpperCase()}
            </TabPanel>
          ))}
        </Tabs>
        {(['hover', 'focus'] as const).map((force) => (
          <Tabs key={force} defaultValue="a">
            <TabList aria-label={`Thẻ đang chọn, ${force}`}>
              <Tab value="a" data-force={force}>
                Thẻ
              </Tab>
            </TabList>
            <TabPanel value="a" />
          </Tabs>
        ))}
      </Case>
      <Case title="Đường dẫn và liên kết quay lại" node="193:37186 · 199:54976">
        <Breadcrumb to="#list" parent="So theo bài nộp" current="SV07" />
        <BackLink to="#guest">Quét không cần tài khoản</BackLink>
      </Case>
      <Case title="Mức nghi vấn" node="177:7184">
        <RiskBadge level="critical" />
        <RiskBadge level="high" />
        <RiskBadge level="review" />
        <RiskBadge level="low" />
      </Case>
      <Case title="Trạng thái quét và chip trạng thái" node="177:7197 · 176:81474" stack>
        {[ScanStatus, StatusChip].map((Component, index) => (
          <div key={index} className={styles.inline}>
            <Component state="waiting" />
            <Component state="scanning" />
            <Component state="done" />
            <Component state="failed" />
          </div>
        ))}
      </Case>
      <Case title="Nút trang" node="182:13631">
        {forces.map((force) => (
          <PageButton key={force ?? 'default'} icon="chevron-right" label="Trang sau" data-force={force} />
        ))}
        <PageButton icon="chevron-right" label="Trang sau" disabled />
      </Case>
      <Case title="Ô số mục" node="182:13670">
        <PageSizeSelect value={pageSize} onValueChange={setPageSize} />
        <Frame id="page-size" title="Ô số mục đang mở, máy tính" width={560} height={260} />
        <Frame id="page-size" title="Ô số mục đang mở, di động" width={180} height={320} />
      </Case>
      <Case title="Popover (tách từ Ô chọn)" node="182:9102">
        <Popover>
          <PopoverTrigger asChild>
            <Button variant="secondary">Mở popover</Button>
          </PopoverTrigger>
          <PopoverContent aria-label="Ví dụ popover">
            <p className={styles.popoverText}>Nội dung tự do</p>
          </PopoverContent>
        </Popover>
      </Case>
    </Group>
  )
}

const topBarLinks = { scans: '#scans', developers: '#dev', account: '#account', login: '#login' }
const sidebarLinks = { usage: '#usage', keys: '#keys', docs: '#docs', home: '#home' }
const resultLinks = {
  back: '#back',
  overview: '#overview',
  submissions: '#submissions',
  clusters: '#clusters',
  graph: '#graph',
  pairs: '#pairs',
  github: '#github',
  docs: '#docs',
  contact: '#contact',
}

function Navigation() {
  const [collapsed, setCollapsed] = useState(false)
  const topBar = { links: topBarLinks, onMenuOpen: noop }
  const result = { links: resultLinks, version: '0.0.0' }
  return (
    <Group title="Điều hướng">
      <Case title="Thanh trên · Trang người dùng" node="177:8387" stack>
        <TopBar {...topBar} active="scans" user={user} />
        <TopBar {...topBar} active="account" user={user} />
        <TopBar {...topBar} active="scans" />
        <TopBar
          {...topBar}
          active="scans"
          user={user}
          actions={
            <>
              <Button variant="secondary" icon="download">
                Tải ZIP
              </Button>
              <Button variant="secondary" icon="share-2">
                Chia sẻ báo cáo
              </Button>
              <IconButton icon="settings" label="Cài đặt" />
            </>
          }
        />
      </Case>
      <Case title="Thanh trên · Di động" node="176:81660" stack>
        <div className={styles.phone}>
          <TopBar {...topBar} />
        </div>
        <div className={styles.phone}>
          <TopBar {...topBar} user={user} />
        </div>
      </Case>
      <Case title="Mục điều hướng" node="177:7250" stack>
        {forces.map((force) => (
          <div key={force ?? 'default'} className={styles.inline}>
            <NavItem className={styles.nav} to="#nav" icon="folder-search" label="Mục" active data-force={force} />
            <NavItem className={styles.nav} to="#nav" icon="folder-search" label="Mục" data-force={force} />
          </div>
        ))}
      </Case>
      <Case title="Thanh bên · Kết quả" node="189:30592">
        <div className={styles.resultSidebar}>
          <ResultSidebar {...result} collapsed={collapsed} onCollapsedChange={setCollapsed} />
        </div>
        <div className={styles.resultSidebar}>
          <ResultSidebar {...result} collapsed={!collapsed} onCollapsedChange={(next) => setCollapsed(!next)} />
        </div>
      </Case>
      <Case title="Thanh bên · Trang nhà phát triển" node="177:7271">
        {(['usage', 'keys', 'docs'] as const).map((page) => (
          <div key={page} className={styles.devSidebar}>
            <DevSidebar active={page} user={user} links={sidebarLinks} />
          </div>
        ))}
      </Case>
    </Group>
  )
}

const sampleFile = { name: 'BT02-LichSuDuyetWeb.zip', size: '1,8 MB' }
const sampleError = {
  title: 'Tệp nặng 34,2 MB, vượt quá giới hạn 20 MB',
  description: 'Bỏ bớt tệp không phải mã nguồn khỏi ZIP rồi chọn lại.',
}

function UploadDemo({ state }: { state: 'default' | 'dragging' | 'selected' | 'error' }) {
  const selected = state === 'selected'
  const [name, setName] = useState(selected ? 'BT02-LichSuDuyetWeb' : '')
  const [language, setLanguage] = useState<ScanLanguage>('auto')
  const [agreed, setAgreed] = useState(selected)
  return (
    <ScanUploadForm
      file={selected ? sampleFile : undefined}
      error={state === 'error' ? sampleError : undefined}
      defaultDragging={state === 'dragging'}
      scanName={name}
      onScanNameChange={setName}
      language={language}
      onLanguageChange={setLanguage}
      agreed={agreed}
      onAgreedChange={setAgreed}
      onFileSelect={noop}
      onSubmit={noop}
    />
  )
}

const phaseNotes: [ScanPhase, string?][] = [
  ['waiting'],
  ['uploading', 'Đang gửi 1,8 MB'],
  ['scanning', 'So sánh 24 bài nộp'],
  ['reviewing', 'Xem lại các cặp đáng ngờ'],
  ['finishing', 'Đang lưu kết quả'],
  ['done'],
]

function Scan() {
  return (
    <Group title="Trang chủ: tải tệp và quét">
      <Case title="Ô tải tệp" node="177:7332" stack>
        {(['default', 'dragging', 'selected', 'error'] as const).map((state) => (
          <div key={state} className={styles.pair} data-state-name={state}>
            <UploadDemo state={state} />
            <UploadDemo state={state} />
          </div>
        ))}
        {phaseNotes.map(([phase, note]) => (
          <div key={phase} className={styles.pair} data-state-name={phase}>
            {['desktop', 'mobile'].map((device) => (
              <ScanProgress
                key={device}
                phase={phase}
                note={note}
                fileName={sampleFile.name}
                detail={phase === 'done' ? '24 bài nộp' : sampleFile.size}
                onViewResult={noop}
                onScanAnother={noop}
              />
            ))}
          </div>
        ))}
      </Case>
      <Case title="Bước quét" node="182:21215" stack>
        {(['done', 'active', 'pending'] as const).map((state) => (
          <ol key={state}>
            <ScanStep number={1} label="Tên bước" note="Ghi chú" state={state} />
          </ol>
        ))}
      </Case>
    </Group>
  )
}

function PaginationDemo({ start, total }: { start: number; total: number }) {
  const [page, setPage] = useState(start)
  const [pageSize, setPageSize] = useState<PageSize>(10)
  return (
    <Pagination
      page={page}
      pageSize={pageSize}
      total={total}
      onPageChange={setPage}
      onPageSizeChange={(size) => {
        setPageSize(size)
        setPage(1)
      }}
    />
  )
}

function History() {
  const actions = { onOpen: noop, onShare: noop, onDelete: noop, onRetry: noop }
  const pagination = {
    page: 1,
    pageSize: 10,
    total: 24,
    onPageChange: noop,
    onPageSizeChange: noop,
  }
  const shared = { ...actions, pagination, items: historyItems }
  const first = historyItems[0]
  return (
    <Group title="Trang chủ: lịch sử lượt quét">
      <Case title="Lịch sử lượt quét" node="176:81624">
        <div className={styles.history}>
          <ScanHistory {...shared} status="ready" />
        </div>
        <div className={styles.history}>
          <ScanHistory {...shared} status="ready" items={[]} />
        </div>
        <div className={styles.history}>
          <ScanHistory {...shared} status="loading" />
        </div>
        <div className={styles.history}>
          <ScanHistory {...shared} status="error" />
        </div>
        <div className={styles.history}>
          <ScanHistory {...shared} status="ready" guestLoginTo="#login" />
        </div>
        <div className={styles.phoneCard}>
          <ScanHistory {...shared} status="ready" />
        </div>
      </Case>
      <Case title="Dòng lịch sử" node="181:85486" stack>
        {first &&
          forces.map((force) => (
            <ul key={force ?? 'default'} className={styles.history}>
              <HistoryRow item={first} onOpen={noop} onShare={noop} onDelete={noop} data-force={force} />
            </ul>
          ))}
      </Case>
      <Case title="Phân trang" node="182:13899" stack>
        {[styles.paginationWide, styles.paginationNarrow].map((size) => (
          <div key={size} className={styles.inline}>
            {[
              [1, 24],
              [2, 24],
              [3, 24],
              [1, 3],
            ].map(([start = 1, total = 0]) => (
              <div key={`${start}-${total}`} className={size}>
                <PaginationDemo start={start} total={total} />
              </div>
            ))}
          </div>
        ))}
      </Case>
    </Group>
  )
}

function Overlays() {
  return (
    <Group title="Hộp thoại và thông báo">
      <Case title="Hộp thoại xác nhận" node="182:9166">
        <Frame id="confirm" title="Xác nhận xóa, máy tính" width={620} height={360} />
        <Frame id="confirm" title="Xác nhận xóa, di động" width={390} height={360} />
      </Case>
      <Case title="Chi tiết lượt quét" node="186:25940">
        {(['done', 'scanning', 'failed'] as const).map((state) => (
          <Frame key={state} id={`detail-${state}`} title={`Chi tiết, ${state}, máy tính`} width={640} height={400} />
        ))}
        {(['done', 'scanning', 'failed'] as const).map((state) => (
          <Frame key={state} id={`detail-${state}`} title={`Chi tiết, ${state}, di động`} width={390} height={480} />
        ))}
      </Case>
      <Case title="Chia sẻ lượt quét" node="186:27784">
        <Frame id="share" title="Chia sẻ, máy tính" width={620} height={440} />
        <Frame id="share" title="Chia sẻ, di động" width={390} height={480} />
      </Case>
      <Case title="Toast" node="186:29460">
        <Frame id="toast" title="Toast" width={560} height={120} />
      </Case>
      <Case title="Banner (tách từ hộp thoại)" node="186:25940 · 186:27784" stack>
        <Banner tone="success">Lượt quét đã hoàn tất.</Banner>
        <Banner tone="progress">Đang quét. Bạn có thể đóng hộp này, lượt quét vẫn chạy.</Banner>
        <Banner tone="error">Máy chủ gặp lỗi khi xử lý bài nộp.</Banner>
        <Banner tone="info">Bất kỳ ai có liên kết này đều xem được kết quả của lượt quét.</Banner>
      </Case>
      <Case title="Nhận định của AI" node="177:8184">
        <div className={styles.verdict}>
          <AiVerdict state="done" level="Cao">
            Các hàm mở trang, lùi, tiến và xóa lịch sử có cùng cấu trúc, cùng thứ tự, chỉ đổi tên sang
            tiếng Việt. Phần in lịch sử của SV22 viết lại bằng vòng lặp while nhưng cho cùng kết quả.
          </AiVerdict>
        </div>
        <div className={styles.verdict}>
          <AiVerdict state="loading" />
        </div>
        <div className={styles.verdict}>
          <AiVerdict state="error" />
        </div>
      </Case>
    </Group>
  )
}

function Shared() {
  return (
    <Group title="Khối dùng chung">
      <Case title="Đầu trang" node="199:52163" stack>
        <PageHeader
          title="Quét tương đồng mã nguồn"
          description="Tải lên bài nộp Python hoặc C++ để tìm các đoạn mã giống nhau."
        />
        <PageHeader
          size="sm"
          title="BT02-LichSuDuyetWeb"
          state="done"
          description="Báo cáo kiểm tra trùng lặp mã nguồn"
        />
        <PageHeader
          size="sm"
          title="BT02-LichSuDuyetWeb"
          state="done"
          details={[
            { label: 'Mã lượt quét', value: 'scan_2026_031', mono: true },
            { label: 'Ngôn ngữ', value: 'Python' },
            { label: 'Tạo lúc', value: '09:42 27/12/2026' },
          ]}
        />
        <PageHeader
          size="md"
          title="Mức dùng API"
          description="Giờ hiển thị theo GMT+7, dữ liệu có thể trễ tối đa 5 phút."
          action={
            <ButtonLink to="#docs" variant="secondary" icon="book-open">
              Xem tài liệu API
            </ButtonLink>
          }
        />
      </Case>
      <Case title="Thẻ chỉ số" node="199:51371">
        <div className={styles.stat}>
          <StatCard
            icon="users"
            label="Chỉ số cluster"
            value={6}
            hint="Theo ngưỡng hiện tại 50%"
            link={{ to: '#clusters', label: 'Xem cluster' }}
          />
        </div>
      </Case>
      <Case title="Điểm tương đồng" node="199:49664">
        <SimilarityScore variant="pill" value={1} level="critical" />
        <SimilarityScore value={1} level="critical" />
        <SimilarityScore variant="bar-short" value={1} level="critical" />
      </Case>
      <Case title="Chip bài nộp và dòng thông tin" node="199:49667 · 199:49839">
        <SubmissionChip code="SV07" />
        <InfoItem icon="file-archive">24 bài nộp</InfoItem>
      </Case>
      <Case title="Dòng mã" node="199:51102" stack>
        <div className={styles.codeFrame}>
          <CodeLine number={1} matched>
            {'class TrinhDuyet:'}
          </CodeLine>
          <CodeLine number={5}>{'        self.so_lan = 0'}</CodeLine>
        </div>
      </Case>
      <Case title="Dòng khác biệt" node="199:51362" stack>
        <div className={styles.codeFrame}>
          <DiffLine number={1} kind="removed">
            {'class BrowserHistory:'}
          </DiffLine>
          <DiffLine number={2} kind="same">
            {'    def __init__(self):'}
          </DiffLine>
          <DiffLine number={1} kind="added">
            {'class TrinhDuyet:'}
          </DiffLine>
        </div>
      </Case>
      {tables.map(({ title, ...table }) => (
        <Case key={title} title={`Bảng · ${title}`} node="199:52479 · 199:54908" stack>
          <Table caption={title} rows={rows} rowKey={(row) => row.id} {...table} />
        </Case>
      ))}
    </Group>
  )
}

export default function UiKit() {
  return (
    <main className={cx(styles.page)}>
      <h1>UI kit</h1>
      <Foundation />
      <Controls />
      <Navigation />
      <Scan />
      <History />
      <Overlays />
      <Shared />
    </main>
  )
}
