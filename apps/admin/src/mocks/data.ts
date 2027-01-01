import { createContext, use } from 'react'
import type { Account, Container, Role, Service } from '../lib/types'

export type AdminData = {
  accounts: Account[]
  services: Service[]
  /** Container đang được khởi động lại. */
  restartingContainers: string[]
  setRole: (accountId: string, role: Role) => void
  setSuspended: (accountId: string, suspended: boolean) => void
  revokeKey: (accountId: string, keyId: string) => void
  restartService: (name: Service['name']) => void
  restartContainer: (name: Container['name']) => void
}

export const AdminDataContext = createContext<AdminData | null>(null)

export function useAdminData() {
  const data = use(AdminDataContext)
  if (!data) throw new Error('useAdminData phải nằm trong MockDataProvider')
  return data
}
