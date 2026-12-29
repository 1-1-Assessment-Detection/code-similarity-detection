import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

export default defineConfig(({ mode }) => {
  // Khóa chỉ nằm ở máy chủ dev, đặt trong .env.local. Không thêm tiền tố VITE_ vì sẽ lộ ra trình duyệt.
  const { CSD_API_KEY } = loadEnv(mode, import.meta.dirname, 'CSD_')
  return {
    plugins: [react()],
    // Cho trang đọc thêm DEVELOPER_URL. Chỉ mở đúng biến này, các biến khác trong .env vẫn không lộ ra trình duyệt.
    envPrefix: ['VITE_', 'DEVELOPER_URL'],
    server: {
      proxy: {
        // Chuyển /api sang backend chạy trên máy, để cookie phiên cùng địa chỉ với trang.
        '/api': {
          target: 'http://localhost:5164',
          headers: CSD_API_KEY ? { 'X-API-Key': CSD_API_KEY } : undefined,
        },
      },
    },
  }
})
