import { Outlet, useLocation } from 'react-router'
import { DevSidebar } from '../components/blocks/DevSidebar'
import { mockUser } from '../mock/account'
import styles from './DevLayout.module.css'

export function DevLayout() {
  const { pathname } = useLocation()

  return (
    <div className={styles.layout}>
      <DevSidebar path={pathname} user={mockUser} />
      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  )
}
