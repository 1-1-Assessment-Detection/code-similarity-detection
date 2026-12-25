import { useEffect, useRef } from 'react'

// Nút "Đăng nhập với Google" chính chủ (Google Identity Services). Trả về ID token.
interface GoogleId {
  initialize: (options: { client_id: string; callback: (r: { credential: string }) => void }) => void
  renderButton: (parent: HTMLElement, options: object) => void
}

declare global {
  interface Window { google?: { accounts: { id: GoogleId } } }
}

const SRC = 'https://accounts.google.com/gsi/client'

export default function GoogleButton({ clientId, onToken }: { clientId: string; onToken: (idToken: string) => void }) {
  const box = useRef<HTMLDivElement>(null)
  const handler = useRef(onToken)

  useEffect(() => { handler.current = onToken })

  useEffect(() => {
    const render = () => {
      if (!window.google || !box.current) return
      window.google.accounts.id.initialize({ client_id: clientId, callback: (r) => handler.current(r.credential) })
      window.google.accounts.id.renderButton(box.current, { theme: 'outline', size: 'large', width: 320, text: 'continue_with', locale: 'vi' })
    }
    if (window.google) { render(); return }

    let script = document.querySelector<HTMLScriptElement>(`script[src="${SRC}"]`)
    if (!script) {
      script = document.createElement('script')
      script.src = SRC
      script.async = true
      document.head.appendChild(script)
    }
    script.addEventListener('load', render)
    return () => script.removeEventListener('load', render)
  }, [clientId])

  return <div className="google" ref={box} />
}
