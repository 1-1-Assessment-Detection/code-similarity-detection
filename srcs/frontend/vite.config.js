import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode }) => {
  // Loaded without the VITE_ prefix on purpose: these values stay in the Node dev server
  // and are never bundled into code that runs in the browser.
  const env = loadEnv(mode, process.cwd(), '');
  const apiProxy = {
    '/api': {
      target: env.CODE_SIMILARITY_API_URL || 'http://localhost:5193',
      changeOrigin: true,
      configure: (proxy) => {
        proxy.on('proxyReq', (request) => {
          if (env.CODE_SIMILARITY_API_KEY) request.setHeader('X-API-Key', env.CODE_SIMILARITY_API_KEY);
        });
      },
    },
  };

  return {
    plugins: [react()],
    server: { proxy: apiProxy },
    preview: { proxy: apiProxy },
    test: {
      environment: 'jsdom',
      setupFiles: './src/test/setup.js',
    },
  };
});
