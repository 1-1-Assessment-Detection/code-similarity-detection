const scoreFormat = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 1 });
const dateTimeFormat = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short' });

export const formatScore = (value) => (value == null ? '—' : `${scoreFormat.format(value)}%`);

export const formatDateTime = (value) => (value ? dateTimeFormat.format(new Date(value)) : '—');

export function formatDuration(from, to) {
  if (!from || !to) return '—';
  const seconds = Math.max(0, Math.round((new Date(to) - new Date(from)) / 1000));
  return `${String(Math.floor(seconds / 60)).padStart(2, '0')}:${String(seconds % 60).padStart(2, '0')}`;
}

export const languageLabel = (language) => (language === 'cpp' ? 'C++' : 'Python');

/** Scan ids are long (scan_2026_<32 hex>); tables show a prefix and keep the full id in a tooltip. */
export const shortScanId = (scanId) => (scanId.length > 20 ? `${scanId.slice(0, 18)}…` : scanId);

export const initials = (value) => value.replace(/[^\p{L}\p{N}]/gu, '').slice(0, 2).toUpperCase() || '?';
