import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { ToastProvider } from './components/ui/Toast'

// Chỉ có khi chạy dev. Khi build, nhánh này bị loại bỏ nên /ui-kit không vào bản phát hành.
const UiKit = import.meta.env.DEV ? lazy(() => import('./ui-kit/UiKit')) : null
const Overlay = import.meta.env.DEV ? lazy(() => import('./ui-kit/Overlay')) : null

export default function App() {
  return (
    <ToastProvider>
      <Suspense>
        <Routes>
          {UiKit && Overlay && (
            <>
              <Route path="/" element={<Navigate to="/ui-kit" replace />} />
              <Route path="/ui-kit" element={<UiKit />} />
              <Route path="/ui-kit/overlay/:id" element={<Overlay />} />
            </>
          )}
          <Route path="*" element={null} />
        </Routes>
      </Suspense>
    </ToastProvider>
  )
}
