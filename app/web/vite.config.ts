import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// Web cho Nhóm 1.2. /api chuyển sang backend; không gắn X-API-Key (API /api/v1/portal không cần khóa).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  return {
    plugins: [react()],
    server: {
      port: 5174,
      proxy: {
        '/api': { target: env.BACKEND_URL || 'http://localhost:5164', changeOrigin: true },
      },
    },
  }
})
