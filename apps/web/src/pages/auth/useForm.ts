import { useState, type SubmitEvent } from 'react'
import { ApiError } from '../../lib/api'

type Errors<Field extends string> = Partial<Record<Field, string>>

/** Phần chung của các form tài khoản: lỗi từng ô, lỗi chung và trạng thái đang gửi. */
export function useForm<Field extends string>() {
  const [errors, setErrors] = useState<Errors<Field>>({})
  const [failure, setFailure] = useState<string>()
  const [pending, setPending] = useState(false)

  /** Chạy một lệnh gọi backend. Lỗi trả về hiện thành thông báo chung. */
  async function run(action: () => Promise<void>) {
    if (pending) return
    setPending(true)
    setFailure(undefined)
    try {
      await action()
    } catch (error) {
      if (!(error instanceof ApiError)) throw error
      setFailure(error.message)
    } finally {
      setPending(false)
    }
  }

  /** Kiểm tra form, đưa con trỏ tới ô lỗi đầu tiên, hợp lệ hết mới gửi. */
  function handleSubmit(
    check: (values: Record<Field, string>) => Errors<Field>,
    send: (values: Record<Field, string>) => Promise<void>,
  ) {
    return (event: SubmitEvent<HTMLFormElement>) => {
      event.preventDefault()
      const form = event.currentTarget
      const values = Object.fromEntries(new FormData(form)) as Record<Field, string>
      const found = check(values)
      setErrors(found)

      const first = (Object.keys(found) as Field[]).find((field) => found[field])
      if (first) {
        const input = form.elements.namedItem(first)
        if (input instanceof HTMLElement) input.focus()
        return
      }
      void run(() => send(values))
    }
  }

  function field(name: Field) {
    return {
      name,
      error: errors[name],
      onChange: () => {
        if (errors[name]) setErrors({ ...errors, [name]: undefined })
      },
    }
  }

  return { failure, pending, run, handleSubmit, field }
}
