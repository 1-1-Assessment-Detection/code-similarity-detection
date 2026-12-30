import type { Container, Server } from '../../lib/types'
import { useAdminData } from '../../mocks/data'
import { server, strainedServer } from '../../mocks/server'

/** Số liệu máy chủ, kèm trạng thái đang khởi động lại. */
export function useServer(strained = false): Server {
  const { restartingContainers } = useAdminData()
  const { resources, containers } = strained ? strainedServer : server
  return {
    resources,
    containers: containers.map(
      (container): Container =>
        restartingContainers.includes(container.name)
          ? { ...container, status: 'restarting' }
          : container,
    ),
  }
}
