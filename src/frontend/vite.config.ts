import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [react()],
    server: {
      // Chuyển /api sang backend và tự gắn X-API-Key, để key không lộ ra trình duyệt
      proxy: {
        '/api': {
          target: env.BACKEND_URL || 'http://localhost:5164',
          changeOrigin: true,
          headers: { 'X-API-Key': env.CSD_API_KEY ?? '' },
        },
      },
    },
  }
})
