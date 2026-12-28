import { useEffect, useRef, useState } from 'react'
import { Banner } from '../../components/ui/Banner'
import { CodeInput } from '../../components/ui/CodeInput'
import styles from './Auth.module.css'
import { SubmitButton } from './SubmitButton'

type CodeFormProps = {
  email: string
  submitLabel: string
  pending: boolean
  /** Backend từ chối mã vừa nhập. */
  rejected?: string
  /** Thời điểm được gửi lại mã. */
  resendAt: number
  onSubmit: (code: string) => void
  /** Trả về câu thông báo của backend, hoặc undefined nếu không gửi được. */
  onResend: () => Promise<string | undefined>
}

export function CodeForm({
  email,
  submitLabel,
  pending,
  rejected,
  resendAt,
  onSubmit,
  onResend,
}: CodeFormProps) {
  const input = useRef<HTMLInputElement>(null)
  const [code, setCode] = useState('')
  const [error, setError] = useState(rejected)
  const [notice, setNotice] = useState<string>()
  const [lastRejected, setLastRejected] = useState(rejected)
  const seconds = useSecondsLeft(resendAt)

  if (rejected !== lastRejected) {
    setLastRejected(rejected)
    setError(rejected)
  }

  useEffect(() => {
    input.current?.focus()
  }, [])

  return (
    <>
      <p className={styles.sentTo}>
        Đã gửi mã tới <strong>{email}</strong>
      </p>
      <div role="status" className={styles.notice}>
        {notice && <Banner tone="info">{notice}</Banner>}
      </div>
      <form
        noValidate
        className={styles.form}
        onSubmit={(event) => {
          event.preventDefault()
          input.current?.focus()
          if (code.length < 6) setError('Vui lòng nhập đủ 6 số.')
          else onSubmit(code)
        }}
      >
        <CodeInput
          ref={input}
          label="Mã 6 số trong email"
          value={code}
          error={error}
          onChange={(value) => {
            setCode(value)
            setError(undefined)
          }}
        />
        <SubmitButton pending={pending}>{submitLabel}</SubmitButton>
      </form>
      {seconds > 0 ? (
        <p className={styles.footer}>Có thể gửi lại mã sau {seconds} giây.</p>
      ) : (
        <p className={styles.footer}>
          Chưa nhận được email?{' '}
          <button
            type="button"
            className={styles.link}
            disabled={pending}
            onClick={() => {
              setNotice(undefined)
              void onResend().then(setNotice)
              input.current?.focus()
            }}
          >
            Gửi lại mã
          </button>
        </p>
      )}
    </>
  )
}

function useSecondsLeft(until: number) {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = setInterval(() => {
      setNow(Date.now())
      if (Date.now() >= until) clearInterval(timer)
    }, 1000)
    return () => clearInterval(timer)
  }, [until])
  return Math.min(60, Math.ceil((until - now) / 1000))
}
