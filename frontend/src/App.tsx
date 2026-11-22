import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { CurrentProfileProvider } from './features/auth/CurrentProfileProvider'
import DashboardPage from './features/auth/DashboardPage'
import LoginPage from './features/auth/LoginPage'
import PendingAccessPage from './features/auth/PendingAccessPage'
import ProtectedRoute from './features/auth/ProtectedRoute'
import SignupPage from './features/auth/SignupPage'
import './App.css'

function App() {
  return (
    <BrowserRouter>
      <CurrentProfileProvider>
        <Routes>
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login/*" element={<LoginPage />} />
          <Route path="/signup/*" element={<SignupPage />} />
          <Route path="/pending-access" element={<PendingAccessPage />} />
          <Route
            path="/dashboard"
            element={
              <ProtectedRoute>
                <DashboardPage />
              </ProtectedRoute>
            }
          />
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      </CurrentProfileProvider>
    </BrowserRouter>
  )
}

export default App
