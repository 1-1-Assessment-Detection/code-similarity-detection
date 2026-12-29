import { useEffect, useEffectEvent, useRef, useState } from 'react'
import { authApi } from '../../lib/auth'
import styles from './Auth.module.css'

type GoogleId = {
  initialize: (options: {
    client_id: string
    callback: (response: { credential: string }) => void
  }) => void
  renderButton: (parent: HTMLElement, options: Record<string, string | number>) => void
}

declare global {
  interface Window {
    google?: { accounts: { id: GoogleId } }
  }
}

const SCRIPT = 'https://accounts.google.com/gsi/client?hl=vi'
const MAX_WIDTH = 400 // Google không cho nút rộng hơn

let loading: Promise<GoogleId> | undefined

function loadGoogle() {
  loading ??= new Promise<GoogleId>((resolve, reject) => {
    const script = document.createElement('script')
    script.src = SCRIPT
    script.async = true
    script.onload = () => {
      if (window.google) resolve(window.google.accounts.id)
      else reject(new Error('Google không khởi động được'))
    }
    script.onerror = () => {
      script.remove()
      loading = undefined // lần mở sau thử tải lại
      reject(new Error('Không tải được script của Google'))
    }
    document.head.append(script)
  })
  return loading
}

/** Nút chính thức của Google. Tự ẩn nếu backend chưa bật đăng nhập Google. */
export function GoogleSignIn({ onCredential }: { onCredential: (idToken: string) => void }) {
  const holder = useRef<HTMLDivElement>(null)
  const [state, setState] = useState<'shown' | 'off' | 'failed'>('shown')
  const receive = useEffectEvent(onCredential)

  useEffect(() => {
    let active = true

    async function show() {
      const { google_client_id: clientId } = await authApi.config()
      if (!active) return
      if (!clientId) {
        setState('off')
        return
      }
      const google = await loadGoogle()
      const parent = holder.current
      if (!active || !parent) return
      google.initialize({
        client_id: clientId,
        callback: ({ credential }) => {
          if (active) receive(credential)
        },
      })
      parent.replaceChildren()
      google.renderButton(parent, {
        type: 'standard',
        theme: 'outline',
        size: 'large',
        text: 'continue_with',
        shape: 'rectangular',
        logo_alignment: 'center',
        locale: 'vi',
        width: Math.min(parent.clientWidth, MAX_WIDTH),
      })
    }

    show().catch(() => {
      if (active) setState('failed')
    })
    return () => {
      active = false
    }
  }, [])

  if (state === 'off') return null
  return (
    <div className={styles.google}>
      <p className={styles.or}>hoặc</p>
      {state === 'failed' ? (
        <p className={styles.googleError}>Chưa tải được nút đăng nhập Google.</p>
      ) : (
        <div ref={holder} className={styles.googleButton} />
      )}
    </div>
  )
}
