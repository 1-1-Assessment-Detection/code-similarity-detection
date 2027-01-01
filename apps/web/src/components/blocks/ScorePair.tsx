import { formatPercent } from '../../lib/format'
import { levelOf, type Pair } from '../../lib/report'
import { RiskBadge } from '../ui/Badges'
import styles from './ScorePair.module.css'

const aiRisk = { high: 'high', medium: 'review', low: 'low' } as const

/** Phần trăm của thuật toán và của AI đặt ngang hàng để so sánh. AI chưa chấm thì chỉ hiện thuật toán. */
export function ScorePair({ pair, threshold }: { pair: Pair; threshold: number }) {
  const { ai_score: aiScore, risk_level: risk } = pair.source
  return (
    <dl className={styles.scores}>
      <div>
        <dt>Thuật toán</dt>
        <dd className={styles.value}>{formatPercent(pair.similarity)}</dd>
        <dd>
          <RiskBadge level={levelOf(pair.similarity, threshold)} />
        </dd>
      </div>
      {aiScore !== null && (
        <div>
          <dt>AI chấm</dt>
          <dd className={styles.value}>{aiScore}%</dd>
          {risk && (
            <dd>
              <RiskBadge level={aiRisk[risk]} />
            </dd>
          )}
        </div>
      )}
    </dl>
  )
}
