import { useMemo, useState } from 'react'
import { ClusterGraph } from '../../components/blocks/ClusterGraph'
import { Bevel } from '../../components/ui/Bevel'
import { RiskBadge } from '../../components/ui/Badges'
import { Checkbox } from '../../components/ui/Checkbox'
import { IconButton } from '../../components/ui/IconButton'
import { Slider } from '../../components/ui/Slider'
import { cx } from '../../lib/cx'
import { formatPercent } from '../../lib/format'
import { CRITICAL, DEFAULT_THRESHOLD, HIGH, levelOf } from '../../lib/report'
import { NoClusters } from './ClustersPage'
import styles from './Graph.module.css'
import { CompareLink } from './pairColumns'
import { ReportHeader } from './parts'
import reportStyles from './Report.module.css'
import { useReport } from './useReport'

export function GraphPage() {
  const { report, clusters, clusterOf, threshold, setThreshold, label } = useReport()
  // Nhớ theo bài chứ không theo nhóm, vì nhóm thay đổi khi kéo ngưỡng.
  const [picked, setPicked] = useState<{ numbers: number[] }>()
  const [showSingles, setShowSingles] = useState(false)

  const numbers = picked?.numbers ?? clusters[0]?.members.map((member) => member.number) ?? []
  const selected = new Set(numbers)
  const openCluster = clusters.find((cluster) =>
    cluster.members.some((member) => selected.has(member.number)),
  )
  const members = clusters.reduce((total, cluster) => total + cluster.members.length, 0)
  const singles = useMemo(
    () => (showSingles ? report.submissions.filter((item) => !clusterOf(item)) : []),
    [showSingles, report, clusterOf],
  )

  const legend = [
    { level: 'critical', from: Math.max(threshold, CRITICAL), to: 100, text: `Từ ${Math.max(threshold, CRITICAL)}%` },
    { level: 'high', from: Math.max(threshold, HIGH), to: CRITICAL },
    { level: 'review', from: threshold, to: HIGH },
  ] as const

  return (
    <>
      <ReportHeader />
      <section className={styles.section}>
        <div className={reportStyles.sectionTitle}>
          <h2>Sơ đồ nhóm</h2>
          <p>Chọn một nhóm hoặc một bài để làm nổi trên sơ đồ</p>
        </div>
        <div className={styles.columns}>
          <Bevel className={styles.graph}>
            <ClusterGraph
              clusters={clusters}
              singles={singles}
              threshold={threshold}
              label={label}
              selected={selected}
              onSelect={(submission) => setPicked({ numbers: [submission.number] })}
              legend={
                <ul className={styles.legend}>
                  {legend.map(({ level, from, to, ...item }) =>
                    from < to ? (
                      <li key={level}>
                        <span className={cx(styles.line, styles[level])} />
                        {'text' in item ? item.text : `${from}% đến dưới ${to}%`}
                      </li>
                    ) : null,
                  )}
                </ul>
              }
              controls={
                <>
                  <div className={styles.threshold}>
                    <span aria-hidden>Ngưỡng ≥ {threshold}%</span>
                    <Slider
                      label="Ngưỡng"
                      value={threshold}
                      onValueChange={setThreshold}
                      className={styles.slider}
                    />
                    <IconButton
                      icon="rotate-ccw"
                      label={`Đặt lại về ${DEFAULT_THRESHOLD}%`}
                      tone="primary"
                      size="sm"
                      onClick={() => setThreshold(DEFAULT_THRESHOLD)}
                    />
                  </div>
                  <div className={styles.singles}>
                    <Checkbox checked={showSingles} onCheckedChange={setShowSingles}>
                      Hiện bài đơn lẻ
                    </Checkbox>
                  </div>
                </>
              }
            />
          </Bevel>
          {clusters.length === 0 ? (
            <NoClusters />
          ) : (
            <div className={styles.list}>
              <header className={styles.item}>
                <h2>
                  {clusters.length} nhóm, {members} bài
                </h2>
                <p>
                  Hai bài chung nhóm khi nối được với nhau qua các cặp từ {threshold}% trở lên.{' '}
                  {report.analyzed - members} bài còn lại không thuộc nhóm nào.
                </p>
              </header>
              <ul>
                {clusters.map((cluster) => {
                  const isOpen = cluster === openCluster
                  return (
                    <li key={cluster.number} className={cx(styles.item, isOpen && styles.open)}>
                      <button
                        type="button"
                        className={styles.summary}
                        aria-expanded={isOpen}
                        onClick={() => setPicked({ numbers: cluster.members.map((member) => member.number) })}
                      >
                        <span>
                          <span className={styles.names}>
                            {cluster.members.map((member) => label(member.name)).join(', ')}
                          </span>
                          <span className={styles.meta}>
                            {cluster.members.length} bài, cao nhất {formatPercent(cluster.best)}
                          </span>
                        </span>
                        <RiskBadge level={levelOf(cluster.best, threshold)} />
                      </button>
                      {isOpen && (
                        <ul className={styles.pairs}>
                          {cluster.pairs.map((pair) => (
                            <li key={`${pair.a.number}-${pair.b.number}`}>
                              <span>
                                {label(pair.a.name)} và {label(pair.b.name)}: {formatPercent(pair.similarity)}
                              </span>
                              <CompareLink a={pair.a} b={pair.b} />
                            </li>
                          ))}
                        </ul>
                      )}
                    </li>
                  )
                })}
              </ul>
            </div>
          )}
        </div>
      </section>
    </>
  )
}
