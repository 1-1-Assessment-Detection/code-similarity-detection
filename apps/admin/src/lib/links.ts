/** Trang quét bài là ứng dụng riêng nên cần địa chỉ đầy đủ. */
const webUrl: string = import.meta.env.VITE_WEB_URL || 'http://localhost:5173'

export const links = {
  accounts: '/accounts',
  account: (id: string) => `/accounts/${id}`,
  services: '/services',
  service: (name: string) => `/services/${name}`,
  serviceLogs: (name: string) => `/services/${name}/logs`,
  server: '/server',
  containerLogs: (name: string) => `/server/${name}/logs`,
  home: webUrl,
}
