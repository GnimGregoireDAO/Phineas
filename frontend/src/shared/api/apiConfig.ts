export const apiBaseUrl = (
  import.meta.env.VITE_API_BASE_URL || 'http://localhost:5131/api/v1'
).replace(/\/+$/, '')
