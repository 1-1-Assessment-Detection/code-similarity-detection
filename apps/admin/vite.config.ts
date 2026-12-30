import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  // Cổng 5173 dành cho apps/web, 5174 cho apps/developer, để chạy được cả ba trang cùng lúc.
  server: { port: 5175, strictPort: true },
})
