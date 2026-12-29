import { useEffect, useState } from 'react'
import { PageHeader } from '../../components/blocks/PageHeader'
import { Banner } from '../../components/ui/Banner'
import { Button } from '../../components/ui/Button'
import { ApiError } from '../../lib/api'
import { authApi } from '../../lib/auth'
import { useSession } from '../../lib/session'
import { AppShell } from '../AppShell'
import styles from './AccountPage.module.css'

export function AccountPage() {
  const { user, setUser } = useSession()
  const [pending, setPending] = useState(false)
  const [failure, setFailure] = useState<string>()

  useEffect(() => {
    document.title = 'Tài khoản · CSD'
  }, [])

  async function logout() {
    setPending(true)
    setFailure(undefined)
    try {
      await authApi.logout()
      setUser(null)
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      setFailure(error.message)
      setPending(false)
    }
  }

  return (
    <AppShell active="account">
      <PageHeader title="Tài khoản" size="md" />
      <dl className={styles.info}>
        <div className={styles.row}>
          <dt>Họ và tên</dt>
          <dd>{user?.name ?? 'Chưa có'}</dd>
        </div>
        <div className={styles.row}>
          <dt>Email</dt>
          <dd>{user?.email}</dd>
        </div>
      </dl>
      {failure && <Banner tone="error">{failure}</Banner>}
      <Button
        variant="secondary"
        icon={pending ? 'loader-circle' : 'log-out'}
        disabled={pending}
        className={styles.logout}
        onClick={() => void logout()}
      >
        Đăng xuất
      </Button>
    </AppShell>
  )
}
