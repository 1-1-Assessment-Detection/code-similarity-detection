const labels = {
  queued: 'Đang chờ',
  processing: 'Đang xử lý',
  done: 'Hoàn tất',
  completed: 'Hoàn tất',
  failed: 'Thất bại',
  high: 'Rủi ro cao',
  medium: 'Trung bình',
  low: 'Rủi ro thấp',
  unrated: 'Chưa đánh giá AI',
};

export default function StatusBadge({ status }) {
  return <span className={`status-badge ${status}`}><i />{labels[status] ?? status}</span>;
}
