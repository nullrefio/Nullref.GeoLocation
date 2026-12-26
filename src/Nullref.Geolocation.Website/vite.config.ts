import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5174,
    strictPort: true, // a taken port fails loudly instead of moving to another platform's port (standards section 26)
    proxy: {
      // The website only exercises the GeoLocation API. In dev, /api (including /api/swagger) goes to
      // the ApiGateway (launchSettings: http://localhost:5200). VITE_API_TARGET overrides, e.g.
      // VITE_API_TARGET=http://geolookup.cc npm run dev
      '/api': {
        target: process.env.VITE_API_TARGET ?? 'http://localhost:5200',
        changeOrigin: true,
      },
    },
  },
})
