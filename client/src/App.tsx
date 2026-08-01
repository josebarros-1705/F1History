import { useEffect } from 'react'
import { Route, Routes, useLocation } from 'react-router-dom'
import { SiteHeader } from './components/SiteHeader'
import { HomePage } from './routes/HomePage'
import { DriversListPage } from './routes/DriversListPage'
import { DriverDetailPage } from './routes/DriverDetailPage'
import { TracksPage } from './routes/TracksPage'

function ScrollToTop() {
  const { pathname } = useLocation()

  useEffect(() => {
    window.scrollTo({ top: 0, behavior: 'instant' })
  }, [pathname])

  return null
}

function App() {
  return (
    <>
      <ScrollToTop />
      <SiteHeader />
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/drivers" element={<DriversListPage />} />
        <Route path="/drivers/:driverId" element={<DriverDetailPage />} />
        <Route path="/tracks" element={<TracksPage />} />
      </Routes>
    </>
  )
}

export default App
