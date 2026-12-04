const labels = {
  completed: 'Hoàn tất',
  processing: 'Đang xử lý',
  failed: 'Lỗi đầu vào',
  high: 'Rủi ro cao',
  medium: 'Trung bình',
  low: 'Rủi ro thấp',
};

export default function StatusBadge({ status }) {
  return <span className={`status-badge ${status}`}><i />{labels[status] ?? status}</span>;
}
