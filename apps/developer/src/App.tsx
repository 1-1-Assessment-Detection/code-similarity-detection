import { Navigate, Route, Routes } from 'react-router'
import { CopyProvider } from './components/ui/CopyProvider'
import { SessionGate } from './pages/auth/SessionGate'
import { DevLayout } from './pages/DevLayout'
import { DocsPage } from './pages/docs/DocsPage'
import { KeysPage } from './pages/keys/KeysPage'
import { UsagePage } from './pages/usage/UsagePage'

export default function App() {
  return (
    <CopyProvider>
      <SessionGate>
        <Routes>
          <Route element={<DevLayout />}>
            <Route path="/usage" element={<UsagePage />} />
            <Route path="/keys" element={<KeysPage />} />
            <Route path="/docs" element={<DocsPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/usage" replace />} />
        </Routes>
      </SessionGate>
    </CopyProvider>
  )
}
