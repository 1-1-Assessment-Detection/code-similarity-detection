import { Outlet, useLocation } from 'react-router'
import { Sidebar } from '../components/blocks/Sidebar'
import { currentUser } from '../mocks/accounts'
import styles from './AdminLayout.module.css'

export function AdminLayout() {
  const { pathname } = useLocation()

  return (
    <div className={styles.layout}>
      <Sidebar path={pathname} user={currentUser} />
      <main className={styles.content}>
        <Outlet />
      </main>
    </div>
  )
}
