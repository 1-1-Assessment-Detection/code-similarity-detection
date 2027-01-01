import { useState } from 'react'
import { useNavigate } from 'react-router'
import { PageHeader } from '../../components/blocks/PageHeader'
import { ScanProgress, ScanUploadForm, type ScanLanguage } from '../../components/blocks/ScanCard'
import { ScanHistory, type HistoryItem } from '../../components/blocks/ScanHistory'
import { Banner } from '../../components/ui/Banner'
import type { PageSize } from '../../components/ui/PageSizeSelect'
import { formatSize } from '../../lib/format'
import { guestScans } from '../../lib/guestScans'
import { scanRun, type ScanRun } from '../../lib/scanRun'
import { useSession } from '../../lib/session'
import { AppShell } from '../AppShell'
import styles from './HomePage.module.css'
import { useScanDialogs } from './ScanDialogs'
import { useScanFile } from './useScanFile'
import { useScanList } from './useScanList'

function progressNote(run: ScanRun) {
  if (run.phase === 'uploading') return `Đang gửi ${formatSize(run.fileSize)}`
  if (run.phase === 'scanning') return `So sánh ${run.submissions} bài nộp`
  if (run.phase === 'reviewing') return 'Xem lại các cặp đáng ngờ'
}

export function HomePage() {
  const { status, user } = useSession()
  const navigate = useNavigate()

  const [scanName, setScanName] = useState('')
  const [language, setLanguage] = useState<ScanLanguage>('auto')
  const [agreed, setAgreed] = useState(false)
  const { file, submissions, error: fileError, select, clear } = useScanFile(language)

  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState<PageSize>(10)
  const { status: listStatus, items, total, retry, run } = useScanList(page, pageSize)

  const isGuest = !user
  // Kèm tên để trang kết quả có tiêu đề ngay trong lúc tải.
  const openResult = (id: string, name: string) => void navigate(`/results/${id}`, { state: { name } })
  const { dialogs, ...rowDialogs } = useScanDialogs({
    isGuest,
    onView: (item) => openResult(item.id, item.name),
    onRemove: (item) => {
      guestScans.remove(item.id)
      if (page > 1 && items.length === 1) setPage(page - 1)
    },
    onRescan: (item) => {
      setScanName(item.name)
      if (run?.phase === 'done') scanRun.clear()
    },
  })
  const onRow = (action: (item: (typeof items)[number]) => void) => (row: HistoryItem) => {
    const item = items.find((entry) => entry.id === row.id)
    if (item) action(item)
  }

  // Lỗi do chính tệp hiện ngay ở ô tải tệp. Lỗi khác thì giữ tệp lại để bấm quét lần nữa.
  const runError = run?.phase === 'failed' ? run.error : undefined
  const error = fileError ?? (runError?.badFile ? runError : undefined)

  return (
    <AppShell active="scans" spacious>
      <PageHeader
        title="Quét tương đồng mã nguồn"
        description="Tải lên bài nộp Python hoặc C++ để tìm các đoạn mã giống nhau."
      />
      <div className={styles.columns}>
        <div className={styles.scan}>
          {runError && !runError.badFile && (
            <Banner tone="error">
              {runError.title}. {runError.description}
            </Banner>
          )}
          {run && run.phase !== 'failed' ? (
            <ScanProgress
              phase={run.phase}
              fileName={run.fileName}
              detail={
                run.phase === 'done' ? `${run.submissions} bài nộp` : formatSize(run.fileSize)
              }
              note={progressNote(run)}
              onViewResult={() => run.scanId && openResult(run.scanId, run.name)}
              onScanAnother={() => {
                scanRun.clear()
                clear()
                setScanName('')
                setAgreed(false)
              }}
            />
          ) : (
            <ScanUploadForm
              file={file && { name: file.name, size: formatSize(file.size) }}
              error={error}
              scanName={scanName}
              onScanNameChange={setScanName}
              language={language}
              onLanguageChange={setLanguage}
              agreed={agreed}
              onAgreedChange={setAgreed}
              checkingSession={status === 'loading'}
              onFileSelect={(selected) => {
                scanRun.clear()
                void select(selected)
              }}
              onSubmit={() => {
                if (!file || status === 'loading') return
                void scanRun.start({
                  file,
                  name: scanName.trim() || file.name.replace(/\.zip$/i, ''),
                  submissions,
                  owner: user?.id ?? null,
                })
              }}
            />
          )}
        </div>
        <ScanHistory
          status={listStatus}
          items={items}
          pagination={{
            page,
            pageSize,
            total,
            onPageChange: setPage,
            onPageSizeChange: (size) => {
              setPageSize(size)
              setPage(1)
            },
          }}
          onRetry={retry}
          guestLoginTo={status === 'ready' && isGuest ? '/login' : undefined}
          onOpen={onRow(rowDialogs.open)}
          onShare={onRow(rowDialogs.share)}
          onDelete={onRow(rowDialogs.remove)}
        />
      </div>
      {dialogs}
    </AppShell>
  )
}
