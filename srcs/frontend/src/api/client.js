// Internal web API of the backend (/api/v1/web), reached through the Vite proxy which adds the API key.
const BASE_PATH = '/api/v1/web/scans';

// Mirrors SubmissionArchiveReader.MaxArchiveBytes in the backend; checked here only to fail early.
export const MAX_ARCHIVE_BYTES = 10 * 1024 * 1024;

const statusMessages = {
  400: 'Dữ liệu gửi lên không hợp lệ.',
  401: 'Backend từ chối API key. Kiểm tra CODE_SIMILARITY_API_KEY trong srcs/frontend/.env.local.',
  404: 'Không tìm thấy dữ liệu yêu cầu.',
  413: 'Tệp tải lên vượt giới hạn của backend.',
};

export class ApiError extends Error {
  constructor(message, status, details = []) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.details = details;
  }
}

async function toApiError(response) {
  let body = null;
  try {
    body = await response.json();
  } catch {
    // Proxy and server errors may have no JSON body.
  }

  const details = body?.errors ? Object.values(body.errors).flat() : [];
  const message = statusMessages[response.status]
    ?? (response.status >= 500 ? 'Backend gặp lỗi hoặc chưa chạy.' : body?.title ?? `Yêu cầu thất bại (${response.status}).`);
  return new ApiError(message, response.status, details);
}

async function request(path, options = {}) {
  let response;
  try {
    response = await fetch(`${BASE_PATH}${path}`, { ...options, headers: { Accept: 'application/json', ...options.headers } });
  } catch {
    throw new ApiError('Không kết nối được tới backend.', 0);
  }

  if (!response.ok) throw await toApiError(response);
  return response.json();
}

const segment = (value) => `/${encodeURIComponent(value)}`;

export const listScans = () => request('');

export const getScan = (scanId) => request(segment(scanId));

export const getPair = (scanId, pairId) => request(`${segment(scanId)}/pairs${segment(pairId)}`);

export function createScan({ assignmentId, language, templateCode, file }) {
  const form = new FormData();
  form.append('assignment_id', assignmentId);
  form.append('language', language);
  if (templateCode) form.append('template_code', templateCode);
  form.append('file', file);
  return request('', { method: 'POST', body: form });
}

export const isPending = (status) => status === 'queued' || status === 'processing';
