import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './i18n'
import LocalizedClerk from './i18n/LocalizedClerk'
import './index.css'

const publishableKey = import.meta.env.VITE_CLERK_PUBLISHABLE_KEY

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    {publishableKey ? (
      <LocalizedClerk clerkKey={publishableKey} />
    ) : (
      <main className="configuration-message">
        <h1>Clerk configuration required</h1>
        <p>
          Add your Clerk publishable key to <code>frontend/.env.local</code>, then restart Vite.
        </p>
      </main>
    )}
  </StrictMode>,
)