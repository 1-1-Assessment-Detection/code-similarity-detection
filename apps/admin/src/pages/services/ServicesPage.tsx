import { useState } from 'react'
import { ErrorPanel } from '../../components/blocks/ErrorPanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Section } from '../../components/blocks/Section'
import { Button } from '../../components/ui/Button'
import { FilterSelect } from '../../components/ui/FilterSelect'
import { formatTime } from '../../lib/format'
import { useAdminData } from '../../mocks/data'
import { deployments, snapshotAt } from '../../mocks/services'
import { useMockView } from '../../mocks/useMockView'
import layout from '../AdminLayout.module.css'
import { DeploymentsSkeleton, DeploymentsTable } from './DeploymentsTable'
import { RestartServiceDialog } from './RestartServiceDialog'
import { ServicesSkeleton, ServicesTable } from './ServicesTable'

const recentCount = 4

export function ServicesPage() {
  const { services } = useAdminData()
  const { loading, failed, reload } = useMockView()
  const [restarting, setRestarting] = useState<string>()

  // Thiết kế mới có một dự án và một môi trường, nên danh sách chọn cũng chỉ có một mục.
  const [project, setProject] = useState('csd')
  const [environment, setEnvironment] = useState('production')

  const updated = !loading && !failed && ` Cập nhật lúc ${formatTime(snapshotAt)}.`

  return (
    <div className={layout.page}>
      <PageHeader
        title="Service"
        description={`Các service trên Railway, đọc qua Railway CLI.${updated || ''}`}
        action={
          <Button variant="secondary" onClick={reload}>
            Làm mới
          </Button>
        }
      />

      {failed ? (
        <ErrorPanel title="Railway CLI đã hết phiên đăng nhập" onRetry={reload}>
          Các service đang chạy không bị ảnh hưởng. Cập nhật RAILWAY_API_TOKEN trên máy chủ rồi thử
          lại.
        </ErrorPanel>
      ) : (
        <>
          <div className={layout.filters}>
            <FilterSelect
              label="Dự án"
              options={[{ value: 'csd', label: 'csd' }]}
              value={project}
              onValueChange={setProject}
            />
            <FilterSelect
              label="Môi trường"
              options={[{ value: 'production', label: 'production' }]}
              value={environment}
              onValueChange={setEnvironment}
            />
          </div>
          {loading ? (
            <ServicesSkeleton />
          ) : (
            <ServicesTable services={services} onRestart={setRestarting} />
          )}
          <Section title="Lần deploy gần đây">
            {loading ? (
              <DeploymentsSkeleton />
            ) : (
              <DeploymentsTable
                caption="Các lần deploy gần đây"
                deployments={deployments.slice(0, recentCount)}
                showService
              />
            )}
          </Section>
        </>
      )}

      {restarting && (
        <RestartServiceDialog name={restarting} onClose={() => setRestarting(undefined)} />
      )}
    </div>
  )
}
