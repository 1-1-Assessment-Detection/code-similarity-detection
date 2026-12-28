const MIN_PASSWORD = 12
const MAX_PASSWORD_BYTES = 72 // giới hạn của backend
const MAX_NAME = 100

// Mỗi hàm trả về câu báo lỗi, hoặc undefined nếu hợp lệ.

export function checkEmail(email: string) {
  if (!email) return 'Vui lòng nhập email.'
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    return 'Email chưa đúng định dạng. Ví dụ: ban@example.com.'
  }
}

export function checkName(name: string) {
  if (!name) return 'Vui lòng nhập họ và tên.'
  if (name.length > MAX_NAME) return `Họ và tên tối đa ${MAX_NAME} ký tự.`
}

export function checkPassword(password: string) {
  if (!password) return 'Vui lòng nhập mật khẩu.'
}

export function checkNewPassword(password: string) {
  if (!password) return 'Vui lòng nhập mật khẩu.'
  if (password.length < MIN_PASSWORD) return `Mật khẩu phải có ít nhất ${MIN_PASSWORD} ký tự.`
  if (new TextEncoder().encode(password).length > MAX_PASSWORD_BYTES) {
    return `Mật khẩu quá dài (tối đa ${MAX_PASSWORD_BYTES} ký tự không dấu).`
  }
}

export function checkConfirm(confirm: string, password: string) {
  if (!confirm) return 'Vui lòng nhập lại mật khẩu.'
  if (confirm !== password) return 'Mật khẩu xác nhận chưa khớp.'
}
