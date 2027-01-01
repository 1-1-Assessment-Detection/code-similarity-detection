import { useState, type ReactNode } from 'react'
import type { Account } from '../lib/types'
import { accounts as initialAccounts } from './accounts'
import { AdminDataContext } from './data'
import { services as mockServices } from './services'

const restartMs = 6000

/** Giữ dữ liệu mẫu trong bộ nhớ, tải lại trang là về ban đầu. Khi có API thật thì thay file này. */
export function MockDataProvider({ children }: { children: ReactNode }) {
  const [accounts, setAccounts] = useState(initialAccounts)
  const [restartingServices, setRestartingServices] = useState<string[]>([])
  const [restartingContainers, setRestartingContainers] = useState<string[]>([])

  const updateAccount = (id: string, update: (account: Account) => Partial<Account>) =>
    setAccounts((current) =>
      current.map((account) => (account.id === id ? { ...account, ...update(account) } : account)),
    )

  function restart(setNames: typeof setRestartingServices, name: string) {
    setNames((names) => [...names, name])
    setTimeout(() => setNames((names) => names.filter((other) => other !== name)), restartMs)
  }

  return (
    <AdminDataContext
      value={{
        accounts,
        services: mockServices.map((service) =>
          restartingServices.includes(service.name)
            ? { ...service, status: 'restarting' }
            : service,
        ),
        restartingContainers,
        setRole: (id, role) => updateAccount(id, () => ({ role })),
        setSuspended: (id, suspended) => updateAccount(id, () => ({ suspended })),
        revokeKey: (id, keyId) =>
          updateAccount(id, ({ keys }) => ({ keys: keys.filter((key) => key.id !== keyId) })),
        restartService: (name) => restart(setRestartingServices, name),
        restartContainer: (name) => restart(setRestartingContainers, name),
      }}
    >
      {children}
    </AdminDataContext>
  )
}
