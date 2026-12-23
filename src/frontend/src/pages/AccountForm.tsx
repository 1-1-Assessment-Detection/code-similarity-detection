import { useState } from 'react'
import type { FormEvent } from 'react'

type FormKind = 'login' | 'register' | 'verify' | 'forgot' | 'check' | 'reset'
type FieldName = 'name' | 'email' | 'password' | 'confirmation' | 'code'
export type FormValues = Record<FieldName, string>
type FieldErrors = Partial<Record<FieldName, string>>

type Field = {
  name: FieldName
  label: string
  placeholder: string
  autoComplete: string
  hint?: string
}

const email: Field = { name: 'email', label: 'Email', placeholder: 'ban@example.com', autoComplete: 'email' }
const newPassword: Field = {
  name: 'password', label: 'Mật khẩu', placeholder: 'Tạo mật khẩu',
  autoComplete: 'new-password', hint: 'Sử dụng ít nhất 12 ký tự.',
}
const confirmation: Field = {
  name: 'confirmation', label: 'Xác nhận mật khẩu', placeholder: 'Nhập lại mật khẩu', autoComplete: 'new-password',
}
const code: Field = { name: 'code', label: 'Mã 6 số trong email', placeholder: '000000', autoComplete: 'one-time-code' }

const forms: Record<FormKind, { action: string; fields: Field[] }> = {
  login: {
    action: 'Đăng nhập',
    fields: [
      { ...email, autoComplete: 'username' },
      { name: 'password', label: 'Mật khẩu', placeholder: 'Nhập mật khẩu', autoComplete: 'current-password' },
    ],
  },
  register: {
    action: 'Tạo tài khoản',
    fields: [
      { name: 'name', label: 'Họ và tên', placeholder: 'Nhập họ và tên', autoComplete: 'name' },
      email, newPassword, confirmation,
    ],
  },
  verify: { action: 'Xác thực', fields: [code] },
  forgot: { action: 'Gửi mã đặt lại', fields: [email] },
  check: { action: 'Tiếp tục', fields: [code] },
  reset: {
    action: 'Lưu mật khẩu mới',
    fields: [
      { ...newPassword, label: 'Mật khẩu mới', placeholder: 'Nhập mật khẩu mới' },
      { ...confirmation, label: 'Xác nhận mật khẩu mới', placeholder: 'Nhập lại mật khẩu mới' },
    ],
  },
}

const inputType: Record<FieldName, string> = {
  name: 'text', email: 'email', password: 'password', confirmation: 'password', code: 'text',
}

function validateField(field: FieldName, values: FormValues, kind: FormKind) {
  switch (field) {
    case 'name':
      if (!values.name) return 'Vui lòng nhập họ và tên.'
      break
    case 'email':
      if (!values.email) return 'Vui lòng nhập email của bạn.'
      if (!/^[^\s@]+@[^\s@.]+(?:\.[^\s@.]+)+$/.test(values.email)) {
        return 'Email chưa đúng định dạng. Ví dụ: ban@example.com.'
      }
      break
    case 'password':
      if (!values.password) return kind === 'reset' ? 'Vui lòng nhập mật khẩu mới.' : 'Vui lòng nhập mật khẩu.'
      if (kind !== 'login' && values.password.length < 12) return 'Mật khẩu phải có ít nhất 12 ký tự.'
      break
    case 'confirmation':
      if (!values.confirmation) return 'Vui lòng nhập lại mật khẩu.'
      if (values.password !== values.confirmation) return 'Mật khẩu xác nhận chưa khớp.'
      break
    case 'code':
      if (!/^\d{6}$/.test(values.code)) return 'Mã gồm 6 chữ số.'
      break
  }
}

type AccountFormProps = {
  kind: FormKind
  busy: boolean
  defaultEmail?: string
  onForgot?: () => void
  onValid: (values: FormValues) => void
}

export default function AccountForm({ kind, busy, defaultEmail, onForgot, onValid }: AccountFormProps) {
  const [errors, setErrors] = useState<FieldErrors>({})
  const { action, fields } = forms[kind]

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)
    const values: FormValues = {
      name: String(data.get('name') ?? '').trim(),
      email: String(data.get('email') ?? '').trim(),
      password: String(data.get('password') ?? ''),
      confirmation: String(data.get('confirmation') ?? ''),
      code: String(data.get('code') ?? '').trim(),
    }
    const nextErrors: FieldErrors = {}
    for (const { name } of fields) {
      const message = validateField(name, values, kind)
      if (!message) continue
      nextErrors[name] = message
      if (kind !== 'login') break
    }
    const firstInvalid = fields.find(({ name }) => nextErrors[name])
    setErrors(nextErrors)

    if (firstInvalid) {
      const input = form.elements.namedItem(firstInvalid.name)
      if (input instanceof HTMLInputElement) input.focus()
      return
    }
    // Không xoá form: máy chủ báo lỗi thì người dùng vẫn còn dữ liệu đã nhập
    onValid(values)
  }

  return (
    <form className={`account-form account-form-${kind}`} noValidate onSubmit={submit}>
      {fields.map(({ name, label, placeholder, autoComplete, hint }) => {
        const id = `account-${name}`
        const message = errors[name] ?? hint
        return (
          <div className="field account-field" key={name}>
            <div className="account-field-label">
              <label htmlFor={id}>{label}</label>
              {name === 'password' && onForgot && (
                <button type="button" className="account-link" onClick={onForgot}>Quên mật khẩu?</button>
              )}
            </div>
            <input id={id} name={name} type={inputType[name]}
              inputMode={name === 'code' ? 'numeric' : undefined} maxLength={name === 'code' ? 6 : undefined}
              autoComplete={autoComplete} placeholder={placeholder} required
              defaultValue={name === 'email' ? defaultEmail : undefined}
              aria-invalid={errors[name] ? true : undefined} aria-describedby={message ? `${id}-message` : undefined}
              onChange={() => {
                if (errors[name]) setErrors((previous) => ({ ...previous, [name]: undefined }))
              }} />
            {message && (
              <p id={`${id}-message`} className={errors[name] ? 'account-field-error' : 'account-small'}>{message}</p>
            )}
          </div>
        )
      })}
      <button className="account-action" type="submit" disabled={busy}>{busy ? 'Đang xử lý...' : action}</button>
    </form>
  )
}
