import type { Status } from '../../components/ui/StatusLabel'
import { isNearLimit, type Container } from '../../lib/types'

/** Container đang chạy mà gần chạm giới hạn RAM thì báo "Sắp hết RAM". */
export const containerStatus = ({ status, memoryMb, memoryLimitMb }: Container): Status =>
  status === 'running' && isNearLimit(memoryMb, memoryLimitMb) ? 'low-memory' : status
