import { Route, Routes } from 'react-router-dom'
import { SiteHeader } from './components/SiteHeader'
import { DriversListPage } from './routes/DriversListPage'
import { DriverDetailPage } from './routes/DriverDetailPage'

function App() {
  return (
    <>
      <SiteHeader />
      <Routes>
        <Route path="/" element={<DriversListPage />} />
        <Route path="/drivers/:driverId" element={<DriverDetailPage />} />
      </Routes>
    </>
  )
}

export default App
