import { ClerkProvider } from '@clerk/react'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App'

const publishableKey = import.meta.env.VITE_CLERK_PUBLISHABLE_KEY
const root = createRoot(document.getElementById('root')!)

root.render(
  <StrictMode>
    {publishableKey ? (
      <ClerkProvider publishableKey={publishableKey}>
        <App />
      </ClerkProvider>
    ) : (
      <main className="configuration-message">
        <h1>Clerk configuration required</h1>
        <p>
          Add your Clerk publishable key to <code>frontend/.env.local</code>,
          then restart Vite.
        </p>
      </main>
    )}
  </StrictMode>,
)
