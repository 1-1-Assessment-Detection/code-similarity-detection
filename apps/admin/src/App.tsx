import { Navigate, Route, Routes } from 'react-router'
import { ToastHost } from './components/ui/ToastHost'
import { links } from './lib/links'
import { MockDataProvider } from './mocks/MockDataProvider'
import { AccountPage } from './pages/accounts/AccountPage'
import { AccountsPage } from './pages/accounts/AccountsPage'
import { AdminLayout } from './pages/AdminLayout'
import { ContainerLogsPage } from './pages/server/ContainerLogsPage'
import { ServerPage } from './pages/server/ServerPage'
import { ServicePage } from './pages/services/ServicePage'
import { ServicesPage } from './pages/services/ServicesPage'

export default function App() {
  return (
    <ToastHost>
      <MockDataProvider>
        <Routes>
          <Route element={<AdminLayout />}>
            <Route path="/accounts" element={<AccountsPage />} />
            <Route path="/accounts/:id" element={<AccountPage />} />
            <Route path="/services" element={<ServicesPage />} />
            <Route path="/services/:name" element={<ServicePage tab="deployments" />} />
            <Route path="/services/:name/logs" element={<ServicePage tab="logs" />} />
            <Route path="/server" element={<ServerPage />} />
            <Route path="/server/:name/logs" element={<ContainerLogsPage />} />
          </Route>
          <Route path="*" element={<Navigate to={links.accounts} replace />} />
        </Routes>
      </MockDataProvider>
    </ToastHost>
  )
}
