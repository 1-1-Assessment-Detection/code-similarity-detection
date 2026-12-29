import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes, useLocation } from 'react-router'
import { ToastProvider } from './components/ui/Toast'
import { GuestOnly, RequireAuth, SessionLayout } from './lib/session'
import { AccountPage } from './pages/account/AccountPage'
import { FlowLayout } from './pages/auth/flow'
import {
  ForgotCodePage,
  ForgotDonePage,
  ForgotEmailPage,
  ForgotNewPasswordPage,
} from './pages/auth/ForgotPages'
import { LoginPage } from './pages/auth/LoginPage'
import { RegisterPage } from './pages/auth/RegisterPage'
import { VerifyEmailPage } from './pages/auth/VerifyEmailPage'
import { HomePage } from './pages/home/HomePage'
import { ClusterPage } from './pages/report/ClusterPage'
import { ClustersPage } from './pages/report/ClustersPage'
import { ComparePage } from './pages/report/ComparePage'
import { GraphPage } from './pages/report/GraphPage'
import { OverviewPage } from './pages/report/OverviewPage'
import { PairsPage } from './pages/report/PairsPage'
import { ReportLayout } from './pages/report/ReportLayout'
import { SharedLink } from './pages/report/SharedLink'
import { SubmissionPage } from './pages/report/SubmissionPage'
import { SubmissionReportPage } from './pages/report/SubmissionReportPage'
import { SubmissionsPage } from './pages/report/SubmissionsPage'

// Chỉ có khi chạy dev. Khi build, nhánh này bị loại bỏ nên /ui-kit không vào bản phát hành.
const UiKit = import.meta.env.DEV ? lazy(() => import('./ui-kit/UiKit')) : null
const Overlay = import.meta.env.DEV ? lazy(() => import('./ui-kit/Overlay')) : null

/** Backend đang tạo liên kết báo cáo dạng "/#/reports/…", nên chuyển sang địa chỉ thật. */
function Home() {
  const { hash } = useLocation()
  return hash.startsWith('#/reports/') ? <Navigate to={hash.slice(1)} replace /> : <HomePage />
}

export default function App() {
  return (
    <ToastProvider>
      <Suspense>
        <Routes>
          {UiKit && Overlay && (
            <>
              <Route path="/ui-kit" element={<UiKit />} />
              <Route path="/ui-kit/overlay/:id" element={<Overlay />} />
            </>
          )}
          <Route element={<SessionLayout />}>
            <Route path="/" element={<Home />} />
            <Route path="/share/:scanId" element={<SharedLink />} />
            <Route path="/reports/:scanId/:submissionId" element={<SubmissionReportPage />} />
            <Route path="/results/:scanId" element={<ReportLayout />}>
              <Route index element={<OverviewPage />} />
              <Route path="submissions" element={<SubmissionsPage />} />
              <Route path="submissions/:submissionNumber" element={<SubmissionPage />} />
              <Route path="clusters" element={<ClustersPage />} />
              <Route path="clusters/:clusterNumber" element={<ClusterPage />} />
              <Route path="graph" element={<GraphPage />} />
              <Route path="pairs" element={<PairsPage />} />
              <Route path="pairs/:left/:right" element={<ComparePage />} />
            </Route>
            <Route element={<FlowLayout />}>
              <Route element={<GuestOnly />}>
                <Route path="/login" element={<LoginPage />} />
                <Route path="/register" element={<RegisterPage />} />
                <Route path="/verify-email" element={<VerifyEmailPage />} />
              </Route>
              <Route path="/forgot-password" element={<ForgotEmailPage />} />
              <Route path="/forgot-password/code" element={<ForgotCodePage />} />
              <Route path="/forgot-password/new" element={<ForgotNewPasswordPage />} />
              <Route path="/forgot-password/done" element={<ForgotDonePage />} />
            </Route>
            <Route element={<RequireAuth />}>
              <Route path="/account" element={<AccountPage />} />
            </Route>
          </Route>
          <Route path="*" element={null} />
        </Routes>
      </Suspense>
    </ToastProvider>
  )
}
