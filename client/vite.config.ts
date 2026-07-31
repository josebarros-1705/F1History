import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // WSL doesn't propagate filesystem events across the Windows-mounted
    // /mnt/c path, so chokidar's native watch never fires here — HMR would
    // silently serve stale files without polling.
    watch: {
      usePolling: true,
    },
    proxy: {
      '/api': {
        target: 'https://localhost:7129',
        changeOrigin: true,
        secure: false,
      },
    },
  },
})
