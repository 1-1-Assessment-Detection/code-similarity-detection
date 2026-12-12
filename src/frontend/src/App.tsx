import { useState } from 'react'
import Header from './components/Header'
import HomePage from './pages/HomePage'
import ResultPage from './pages/ResultPage'

export default function App() {
  const [page, setPage] = useState<'home' | 'result'>('home')
  return (
    <>
      <Header onHome={() => setPage('home')} />
      {page === 'home' ? <HomePage onView={() => setPage('result')} /> : <ResultPage onBack={() => setPage('home')} />}
    </>
  )
}
