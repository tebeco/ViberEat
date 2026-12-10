import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const apiTarget = process.env.API_PROXY_TARGET;

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: apiTarget ? {
      '/api': {
        target: apiTarget,
        changeOrigin: true,
      },
    } : undefined,
  },
});
