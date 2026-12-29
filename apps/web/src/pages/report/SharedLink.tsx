import { Navigate, useParams } from 'react-router'

/** Liên kết chia sẻ ngắn gọn, mở ra trang kết quả. */
export function SharedLink() {
  const { scanId = '' } = useParams()
  return <Navigate to={`/results/${scanId}`} replace />
}
