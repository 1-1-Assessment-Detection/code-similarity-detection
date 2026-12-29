import { Outlet, useLocation } from 'react-router'
import { DevSidebar } from '../components/blocks/DevSidebar'
import { useSession } from './auth/SessionGate'
import styles from './DevLayout.module.css'

export function DevLayout() {
  const { pathname } = useLocation()
  const { user, logout } = useSession()

  return (
    <div className={styles.layout}>
      <DevSidebar path={pathname} user={user} onLogout={logout} />
      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  )
}
