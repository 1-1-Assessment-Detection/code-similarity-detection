import type { Pair } from '../api'

const level = { low: 'Thấp', medium: 'Cần xem', high: 'Cao' }

// Đánh giá của AI cho một cặp được gửi AI
export default function AiNote({ pair }: { pair: Pair }) {
  if (pair.ai_status === 'pending') return <span className="meta">AI đang đánh giá...</span>
  if (pair.ai_status === 'failed') return <span className="meta">AI chưa đánh giá được cặp này.</span>
  return (
    <div>
      <strong>Giải thích của AI{pair.risk_level && ` · Mức nghi vấn: ${level[pair.risk_level]}`}</strong>
      <div style={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{pair.ai_explanation}</div>
    </div>
  )
}
