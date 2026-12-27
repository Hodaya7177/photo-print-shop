import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // Sends /orders requests to the .NET service, so the service does not need CORS settings.
    proxy: { '/orders': 'http://localhost:5010' },
  },
})
