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

/** Nút chính thức của Google. Đây là cách đăng nhập duy nhất, nên không hiện được thì phải báo. */
export function GoogleSignIn({ onCredential }: { onCredential: (idToken: string) => void }) {
  const holder = useRef<HTMLDivElement>(null)
  const [problem, setProblem] = useState<string>()
  const receive = useEffectEvent(onCredential)

  useEffect(() => {
    let active = true

    async function show() {
      const { google_client_id: clientId } = await authApi.config()
      if (!active) return
      if (!clientId) {
        setProblem('Máy chủ chưa bật đăng nhập Google.')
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
      if (active) setProblem('Chưa tải được nút đăng nhập Google. Hãy tải lại trang.')
    })
    return () => {
      active = false
    }
  }, [])

  if (problem) return <p className={styles.problem}>{problem}</p>
  return <div ref={holder} className={styles.googleButton} />
}
