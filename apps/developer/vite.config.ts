import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  // Cổng 5173 dành cho apps/web, để chạy được cả hai trang cùng lúc.
  server: {
    port: 5174,
    strictPort: true,
    // Chuyển /api sang backend chạy trên máy.
    proxy: { '/api': 'http://localhost:5164' },
  },
})
