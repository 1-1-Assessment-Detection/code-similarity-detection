const NO_RESPONSE = 'Máy chủ chưa phản hồi. Kiểm tra kết nối mạng rồi thử lại.'
const TIMEOUT_MS = 30_000

/** `message` lấy từ backend, hiện thẳng cho người dùng. */
export class ApiError extends Error {
  /** Mã HTTP; 0 = không nhận được trả lời. */
  readonly status: number

  constructor(message: string, status = 0) {
    super(message)
    this.status = status
  }
}

type Method = 'GET' | 'POST' | 'PATCH' | 'DELETE'

/** Gọi backend. Mọi lỗi, kể cả mất mạng, đều thành ApiError có câu báo dễ hiểu. */
export function request<T>(method: Method, path: string, body?: object): Promise<T> {
  // 204: làm xong, không có nội dung trả về.
  return send(method, path, (response) => (response.status === 204 ? undefined : response.json()), body)
}

/** Tải một tệp từ backend, lỗi báo như `request`. */
export const requestFile = (path: string) => send<Blob>('GET', path, (response) => response.blob())

async function send<T>(
  method: Method,
  path: string,
  read: (response: Response) => unknown,
  body?: object,
): Promise<T> {
  let response: Response
  let data: unknown
  try {
    response = await fetch(`/api/v1/${path}`, {
      method,
      headers: body && { 'Content-Type': 'application/json' },
      body: body && JSON.stringify(body),
      signal: AbortSignal.timeout(TIMEOUT_MS),
    })
    data = await (response.ok ? read(response) : response.json())
  } catch {
    throw new ApiError(NO_RESPONSE)
  }
  if (response.ok) return data as T
  // Phiên hết hạn hoặc bị gỡ quyền giữa chừng: tải lại trang để SessionGate xét lại.
  const lost = response.status === 401 || response.status === 403
  if (lost && path.startsWith('portal/') && path !== 'portal/me') window.location.reload()
  throw new ApiError((data as { message?: string } | null)?.message ?? NO_RESPONSE, response.status)
}
