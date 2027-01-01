export const NO_RESPONSE = 'Máy chủ chưa phản hồi. Kiểm tra kết nối mạng rồi thử lại.'

/** `code` là mã lỗi của backend, ví dụ "invalid_code". `message` hiện thẳng cho người dùng. */
export class ApiError extends Error {
  readonly code: string

  constructor(code: string, message: string) {
    super(message)
    this.code = code
  }
}

export function toApiError(body: unknown) {
  const { error, message } = (body ?? {}) as { error?: string; message?: string }
  return new ApiError(error ?? 'unknown', message ?? NO_RESPONSE)
}

// Phiên nằm trong cookie HttpOnly do backend đặt, trình duyệt tự gửi kèm.
export async function request<T>(path: string, body?: object): Promise<T> {
  let data: unknown
  let ok: boolean
  try {
    const response = await fetch(`/api/v1/${path}`, {
      method: body ? 'POST' : 'GET',
      headers: body && { 'Content-Type': 'application/json' },
      body: body && JSON.stringify(body),
    })
    ok = response.ok
    data = await response.json()
  } catch {
    throw new ApiError('no_response', NO_RESPONSE)
  }
  if (ok) return data as T
  throw toApiError(data)
}

/** Lấy một tệp. Khi lỗi, backend trả JSON nên đọc riêng để không lẫn vào nội dung tệp. */
export async function requestFile(path: string): Promise<Blob> {
  let failure: unknown
  try {
    const response = await fetch(`/api/v1/${path}`)
    if (response.ok) return await response.blob()
    failure = await response.json()
  } catch {
    throw new ApiError('no_response', NO_RESPONSE)
  }
  throw toApiError(failure)
}
