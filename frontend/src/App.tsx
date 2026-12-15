import { useTranslation } from 'react-i18next'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { CurrentProfileProvider } from './features/auth/CurrentProfileProvider'
import DashboardPage from './features/dashboard/DashboardPage'
import MessagingPage from './features/messaging/MessagingPage'
import { CallingProvider } from './features/calling/CallingProvider'
import { MessagingProvider } from './features/messaging/MessagingProvider'
import LoginPage from './features/auth/LoginPage'
import PendingAccessPage from './features/auth/PendingAccessPage'
import AppShell from './shared/layout/AppShell'
import ProtectedRoute from './shared/routing/ProtectedRoute'
import SignupPage from './features/auth/SignupPage'
import UsersPage from './features/users/UsersPage'
import ClientCreatePage from './features/clients/ClientCreatePage'
import ClientDetailPage from './features/clients/ClientDetailPage'
import ClientEditPage from './features/clients/ClientEditPage'
import ClientListPage from './features/clients/ClientListPage'
import TransactionCreatePage from './features/transactions/TransactionCreatePage'
import TransactionDetailPage from './features/transactions/TransactionDetailPage'
import TransactionListPage from './features/transactions/TransactionListPage'
import VehicleDetailPage from './features/vehicles/VehicleDetailPage'
import VehicleListPage from './features/vehicles/VehicleListPage'
import VehicleCreatePage from './features/vehicles/VehicleCreatePage'
import VehicleEditPage from './features/vehicles/VehicleEditPage'
import QrLabelPage from './features/vehicles/qr/QrLabelPage'
import QrScanPage from './features/vehicles/qr/QrScanPage'
import AnnouncementsPage from './features/listings/components/AnnouncementsPage'
import AssistantPage from './features/assistant/AssistantPage'
import PrivacyPage from './features/privacy/PrivacyPage'
import './features/vehicles/vehicles.css'
import './App.css'
function App() {
  useTranslation()

  return (
    <BrowserRouter>
      <CurrentProfileProvider>
        <Routes>
          <Route path="/" element={<Navigate to="/login" replace />} />
          <Route path="/login/*" element={<LoginPage />} />
          <Route path="/signup/*" element={<SignupPage />} />
          <Route path="/pending-access" element={<PendingAccessPage />} />
          <Route path="/privacy" element={<PrivacyPage />} />
          <Route element={<ProtectedRoute />}>
            <Route
              element={
                <CallingProvider>
                  <MessagingProvider>
                    <AppShell />
                  </MessagingProvider>
                </CallingProvider>
              }
            >
              <Route path="/dashboard" element={<DashboardPage />} />
              <Route
                path="/messaging"
                element={<MessagingPage />}
              />
              <Route path="/vehicles" element={<VehicleListPage />} />
              <Route path="/vehicles/new" element={<VehicleCreatePage />} />
              <Route path="/scan" element={<QrScanPage />} />
              {import.meta.env.VITE_ASSISTANT_SEARCH_ENABLED === 'true' ? (
                <Route path="/assistant" element={<AssistantPage />} />
              ) : null}
              <Route
                element={<ProtectedRoute roles={['Director']} />}
              >
                <Route path="/users" element={<UsersPage />} />
              </Route>
              <Route element={<ProtectedRoute roles={['Director', 'SalesAdvisor']} />}>
                  <Route path="/clients" element={<ClientListPage />} />
                  <Route path="/clients/new" element={<ClientCreatePage />} />
                  <Route path="/clients/:clientId" element={<ClientDetailPage />} />
                  <Route path="/clients/:clientId/edit" element={<ClientEditPage />} />
                  <Route path="/transactions" element={<TransactionListPage />} />
                  <Route path="/transactions/new" element={<TransactionCreatePage />} />
                  <Route path="/transactions/:transactionId" element={<TransactionDetailPage />} />
                  <Route path="/announcements" element={<AnnouncementsPage />} />
              </Route>
              <Route path="/vehicles/:vehicleId" element={<VehicleDetailPage />} />
              <Route path="/vehicles/:vehicleId/edit" element={<VehicleEditPage />} />
              <Route path="/vehicles/:vehicleId/qr" element={<QrLabelPage />} />
            </Route>
          </Route>
          <Route path="*" element={<Navigate to="/login" replace />} />
        </Routes>
      </CurrentProfileProvider>
    </BrowserRouter>
  )
}

export default App