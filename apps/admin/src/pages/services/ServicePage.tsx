import { useState } from 'react'
import { Navigate, useParams } from 'react-router'
import { DetailHeader } from '../../components/blocks/DetailHeader'
import { StatStrip } from '../../components/blocks/StatStrip'
import { Button } from '../../components/ui/Button'
import { SegmentGroup, SegmentLink } from '../../components/ui/Segments'
import { formatMemory, formatNumber } from '../../lib/format'
import { links } from '../../lib/links'
import type { Service } from '../../lib/types'
import { useAdminData } from '../../mocks/data'
import { deployments } from '../../mocks/services'
import layout from '../AdminLayout.module.css'
import { DeploymentsTable } from './DeploymentsTable'
import { RedeployDialog } from './RedeployDialog'
import { RestartServiceDialog } from './RestartServiceDialog'
import { ServiceLogs } from './ServiceLogs'
import styles from './ServicePage.module.css'

type Tab = 'deployments' | 'logs'

function describe({ domain, source }: Service) {
  return source.type === 'repo'
    ? `${domain}, triển khai từ thư mục ${source.path} trên nhánh ${source.branch}`
    : `${domain}, triển khai từ image ${source.image}`
}

export function ServicePage({ tab }: { tab: Tab }) {
  const { name } = useParams()
  const service = useAdminData().services.find((other) => other.name === name)
  if (!service) return <Navigate to={links.services} replace />
  return <ServiceDetail key={service.name} service={service} tab={tab} />
}

function ServiceDetail({ service, tab }: { service: Service; tab: Tab }) {
  const [dialog, setDialog] = useState<'restart' | 'redeploy'>()
  const close = () => setDialog(undefined)
  const { name, requests, errors, p95Ms } = service
  const own = deployments.filter((deployment) => deployment.service === name)

  const stats = [
    { label: 'CPU', value: formatNumber(service.cpu, 2), unit: `/ ${service.cpuLimit} vCPU` },
    {
      label: 'RAM',
      value: formatMemory(service.memoryMb),
      unit: `/ ${formatMemory(service.memoryLimitMb)}`,
    },
    {
      label: 'Yêu cầu trong 1 giờ qua',
      value: formatNumber(requests),
      unit: errors > 0 ? `${formatNumber(errors)} lỗi` : 'không có lỗi',
    },
    p95Ms === null
      ? { label: '95% yêu cầu xong trong', value: 'Chưa có' }
      : { label: '95% yêu cầu xong trong', value: formatNumber(p95Ms), unit: 'ms' },
  ]

  const tabs = (
    <SegmentGroup aria-label={`Thông tin của ${name}`}>
      <SegmentLink to={links.service(name)} active={tab === 'deployments'}>
        Lần deploy
      </SegmentLink>
      <SegmentLink to={links.serviceLogs(name)} active={tab === 'logs'}>
        Log
      </SegmentLink>
    </SegmentGroup>
  )

  return (
    <div className={layout.page}>
      <DetailHeader
        parent={{ to: links.services, label: 'Service' }}
        name={name}
        status={service.status}
        description={describe(service)}
        actions={
          <>
            <Button
              variant="secondary"
              icon="rotate-ccw"
              disabled={service.status === 'restarting'}
              onClick={() => setDialog('restart')}
            >
              Khởi động lại
            </Button>
            <Button icon="upload" onClick={() => setDialog('redeploy')}>
              Deploy lại
            </Button>
          </>
        }
      />
      <StatStrip stats={stats} />
      <div className={styles.content}>
        {tab === 'logs' ? (
          <ServiceLogs name={name} tabs={tabs} />
        ) : (
          <>
            {tabs}
            <DeploymentsTable caption={`Các lần deploy của ${name}`} deployments={own} />
          </>
        )}
      </div>
      {dialog === 'restart' && <RestartServiceDialog name={name} onClose={close} />}
      {dialog === 'redeploy' && (
        <RedeployDialog
          service={service}
          commit={own.find(({ status }) => status === 'running')?.commit ?? null}
          onClose={close}
        />
      )}
    </div>
  )
}
