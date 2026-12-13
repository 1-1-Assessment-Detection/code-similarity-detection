import { useState } from 'react'
import Header from './components/Header'
import ErrorBoundary from './components/ErrorBoundary'
import type { Pair } from './api'
import HomePage from './pages/HomePage'
import ResultPage from './pages/ResultPage'
import ComparePage from './pages/ComparePage'

type View =
  | { name: 'home' }
  | { name: 'result'; scanId: string }
  | { name: 'compare'; scanId: string; pair: Pair }

export default function App() {
  const [view, setView] = useState<View>({ name: 'home' })
  return (
    <ErrorBoundary>
      <Header onHome={() => setView({ name: 'home' })} />
      {view.name === 'home' && <HomePage onView={(scanId) => setView({ name: 'result', scanId })} />}
      {view.name === 'result' && (
        <ResultPage scanId={view.scanId} onBack={() => setView({ name: 'home' })}
          onCompare={(pair) => setView({ name: 'compare', scanId: view.scanId, pair })} />
      )}
      {view.name === 'compare' && (
        <ComparePage scanId={view.scanId} pair={view.pair}
          onBack={() => setView({ name: 'result', scanId: view.scanId })} />
      )}
    </ErrorBoundary>
  )
}
