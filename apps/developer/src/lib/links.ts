/** Hai trang là hai ứng dụng riêng, nên trang quét bài cần địa chỉ đầy đủ. */
const webUrl: string = import.meta.env.VITE_WEB_URL || 'http://localhost:5173'

export const links = { usage: '/usage', keys: '/keys', docs: '/docs', home: webUrl }
