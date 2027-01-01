import { useCallback, useMemo, useState } from 'react'
import { Outlet, useLocation, useParams } from 'react-router'
import { MessagePanel } from '../../components/blocks/MessagePanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { ResultSidebar } from '../../components/blocks/Sidebars'
import { Button, ButtonLink } from '../../components/ui/Button'
import { IconButton } from '../../components/ui/IconButton'
import { NavItem } from '../../components/ui/Links'
import { buildReport, DEFAULT_THRESHOLD, findClusters } from '../../lib/report'
import { scansApi } from '../../lib/scans'
import { useMediaQuery } from '../../lib/useMediaQuery'
import { useRequest } from '../../lib/useRequest'
import { version } from '../../../package.json'
import { AppShell } from '../AppShell'
import { createLabels } from './createLabels'
import styles from './Report.module.css'
import { ReportSettings } from './ReportSettings'
import { ReportSkeleton } from './ReportSkeleton'
import { useReportSharing } from './useReportSharing'
import { ReportContext, type ReportValue } from './useReport'

const REPOSITORY = 'https://github.com/1-1-Assessment-Detection/code-similarity-detection'
const POLL_DELAY = 5000

const pages = ['submissions', 'clusters', 'graph', 'pairs'] as const

/** Khung chung của mọi trang kết quả: tải lượt quét một lần, giữ ngưỡng và cài đặt. */
export function ReportLayout() {
  const { scanId = '' } = useParams()
  // Mỗi lượt quét có cài đặt riêng.
  return <ReportShell key={scanId} scanId={scanId} />
}

function ReportShell({ scanId }: { scanId: string }) {
  const { pathname, state } = useLocation()
  const narrow = useMediaQuery('(width < 1100px)')
  const [threshold, setThreshold] = useState(DEFAULT_THRESHOLD)
  const [hideNames, setHideNames] = useState(false)
  const [settingsOpen, setSettingsOpen] = useState(false)
  const [collapsedChoice, setCollapsedChoice] = useState<boolean>()

  const load = useCallback(() => scansApi.get(scanId), [scanId])
  const { data: scan, error, retry } = useRequest(load, ({ ai_pending }) =>
    ai_pending > 0 ? POLL_DELAY : undefined,
  )
  const sharing = useReportSharing(scanId, scan?.name ?? '')

  const base = `/results/${scanId}`
  const [, , , section, , second] = pathname.split('/')
  const active = pages.find((page) => page === section) ?? 'overview'
  // Trang so sánh cần bề ngang cho hai bài, nên mặc định thu gọn thanh bên.
  const comparing = section === 'pairs' && Boolean(second)
  const collapsed = collapsedChoice ?? (comparing || settingsOpen || narrow)

  const value = useMemo((): ReportValue | null => {
    if (!scan) return null
    const report = buildReport(scan)
    const clusters = findClusters(report.pairs, threshold)
    const clusterOf = new Map(clusters.flatMap((item) => item.members.map((member) => [member, item])))
    return {
      scan,
      report,
      clusters,
      clusterOf: (submission) => clusterOf.get(submission),
      threshold,
      setThreshold,
      ...createLabels(
        report.submissions,
        scan.skipped.map((item) => item.submission),
        hideNames,
      ),
      paths: {
        submission: ({ number }) => `${base}/submissions/${number}`,
        cluster: ({ number }) => `${base}/clusters/${number}`,
        compare: (a, b) => `${base}/pairs/${a.number}/${b.number}`,
        page: (page) => `${base}/${page}`,
      },
    }
  }, [scan, threshold, hideNames, base])

  const disabled = !scan
  const actions = (
    <>
      <Button
        variant="secondary"
        icon={sharing.downloading ? 'loader-circle' : 'download'}
        disabled={disabled || sharing.downloading}
        onClick={sharing.download}
      >
        Tải ZIP
      </Button>
      <Button variant="secondary" icon="share-2" disabled={disabled} onClick={sharing.share}>
        Chia sẻ báo cáo
      </Button>
      <IconButton
        icon={settingsOpen ? 'x' : 'settings'}
        label={settingsOpen ? 'Đóng cài đặt báo cáo' : 'Cài đặt báo cáo'}
        tone="strong"
        aria-expanded={settingsOpen}
        onClick={() => setSettingsOpen(!settingsOpen)}
      />
    </>
  )

  const passedName: unknown = state?.name
  const title = typeof passedName === 'string' ? passedName : 'Kết quả quét'
  const notFound = error?.code === 'not_found'

  let content
  if (value && scan?.status === 'failed') {
    content = (
      <>
        <PageHeader size="sm" title={scan.name} state="failed" />
        <MessagePanel tone="error" title="Lượt quét không thành công" action={<ButtonLink to="/">Quét lại</ButtonLink>}>
          Máy chủ gặp lỗi khi xử lý bài nộp, nên lượt quét này không có kết quả.
        </MessagePanel>
      </>
    )
  } else if (value) {
    content = (
      <ReportContext value={value}>
        <Outlet />
      </ReportContext>
    )
  } else if (error) {
    content = (
      <>
        <PageHeader size="sm" title={title} />
        <MessagePanel
          tone="error"
          title={notFound ? 'Không tìm thấy lượt quét' : 'Chưa tải được kết quả quét'}
          action={
            notFound ? <ButtonLink to="/">Về trang quét</ButtonLink> : <Button onClick={retry}>Thử lại</Button>
          }
        >
          {notFound
            ? 'Liên kết không đúng, hoặc lượt quét thuộc về một tài khoản khác. Nếu là của bạn, hãy đăng nhập rồi mở lại.'
            : error.message}
        </MessagePanel>
      </>
    )
  } else {
    content = (
      <>
        <PageHeader size="sm" title={title} />
        <ReportSkeleton />
      </>
    )
  }

  return (
    <AppShell
      active="scans"
      actions={narrow ? undefined : actions}
      sidebar={
        <ResultSidebar
          active={active}
          links={{
            back: '/',
            overview: base,
            submissions: `${base}/submissions`,
            clusters: `${base}/clusters`,
            graph: `${base}/graph`,
            pairs: `${base}/pairs`,
            github: REPOSITORY,
            docs: `${REPOSITORY}/tree/main/docs`,
            contact: `${REPOSITORY}/issues`,
          }}
          version={version}
          collapsed={collapsed}
          onCollapsedChange={setCollapsedChoice}
        />
      }
      menu={
        <>
          <NavItem to={base} icon="chart-column" label="Tổng quan" active={active === 'overview'} />
          <NavItem to={`${base}/submissions`} icon="file-code" label="So theo bài nộp" active={active === 'submissions'} />
          <NavItem to={`${base}/clusters`} icon="users" label="So theo cluster" active={active === 'clusters'} />
          {/* Tạm ẩn, bỏ chú thích để hiện lại (cùng với thanh bên trong Sidebars). */}
          {/* <NavItem to={`${base}/graph`} icon="waypoints" label="So theo graph" active={active === 'graph'} /> */}
          <NavItem to={`${base}/pairs`} icon="list-ordered" label="So theo cặp" active={active === 'pairs'} />
          <hr className={styles.menuRule} />
        </>
      }
      panel={
        settingsOpen && (
          <ReportSettings
            threshold={threshold}
            onThresholdChange={setThreshold}
            hideNames={hideNames}
            onHideNamesChange={setHideNames}
            onClose={() => setSettingsOpen(false)}
          />
        )
      }
    >
      <div className={comparing ? styles.wideContent : styles.content}>
        {narrow && <div className={styles.inlineActions}>{actions}</div>}
        {content}
      </div>
      {sharing.dialogs}
    </AppShell>
  )
}
