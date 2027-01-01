import { useState } from 'react'
import { ErrorPanel } from '../../components/blocks/ErrorPanel'
import { PageHeader } from '../../components/blocks/PageHeader'
import { ResourceList, ResourceRow, ResourceSkeleton } from '../../components/blocks/ResourceRow'
import { Section } from '../../components/blocks/Section'
import { Button } from '../../components/ui/Button'
import { TextLink } from '../../components/ui/Links'
import { WarningBanner } from '../../components/ui/WarningBanner'
import { formatMemory, formatTime } from '../../lib/format'
import { links } from '../../lib/links'
import { lastSeenAt } from '../../mocks/server'
import { snapshotAt } from '../../mocks/services'
import { useMockView } from '../../mocks/useMockView'
import layout from '../AdminLayout.module.css'
import { ContainersSkeleton, ContainersTable } from './ContainersTable'
import { containerStatus } from './containerStatus'
import { RestartContainerDialog } from './RestartContainerDialog'
import { useServer } from './useServer'

export function ServerPage() {
  const { loading, failed, strained, reload } = useMockView()
  const { resources, containers } = useServer(strained)
  const [restarting, setRestarting] = useState<string>()

  function updated() {
    if (loading) return ''
    if (failed) return ` Có dữ liệu lần cuối lúc ${formatTime(lastSeenAt)}.`
    return ` Cập nhật lúc ${formatTime(snapshotAt)}, tự làm mới sau mỗi 10 giây.`
  }

  function renderContent() {
    if (failed) {
      return (
        <ErrorPanel title="Không kết nối được máy chủ" onRetry={reload}>
          Máy chủ có thể đang tắt hoặc mất mạng. Kiểm tra VM trên trang quản lý Azure rồi thử lại.
        </ErrorPanel>
      )
    }
    return (
      <>
        {!loading &&
          containers
            .filter((container) => containerStatus(container) === 'low-memory')
            .map(({ name, memoryMb, memoryLimitMb }) => (
              <WarningBanner
                key={name}
                action={<TextLink to={links.containerLogs(name)}>Xem log {name}</TextLink>}
              >
                Container {name} đang dùng {formatMemory(memoryMb)} trên giới hạn{' '}
                {formatMemory(memoryLimitMb)}. Nếu vượt giới hạn, Docker sẽ tắt container này.
              </WarningBanner>
            ))}
        <ResourceList>
          {resources.map((resource) =>
            loading ? (
              <ResourceSkeleton key={resource.name} name={resource.name} />
            ) : (
              <ResourceRow key={resource.name} resource={resource} />
            ),
          )}
        </ResourceList>
        <Section title="Container trên máy này">
          {loading ? (
            <ContainersSkeleton />
          ) : (
            <ContainersTable containers={containers} onRestart={setRestarting} />
          )}
        </Section>
      </>
    )
  }

  return (
    <div className={layout.page}>
      <PageHeader
        title="Máy chủ"
        description={`VM chạy API, cơ sở dữ liệu và cổng HTTPS bằng Docker.${updated()}`}
        action={
          <Button variant="secondary" onClick={reload}>
            Làm mới
          </Button>
        }
      />
      {renderContent()}
      {restarting && (
        <RestartContainerDialog name={restarting} onClose={() => setRestarting(undefined)} />
      )}
    </div>
  )
}
