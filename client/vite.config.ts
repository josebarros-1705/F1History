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
      // Port 5249 is bound by BOTH launchSettings profiles ("http" and
      // "https"), while 7129 exists only under "https" — targeting 5249 means
      // the proxy works whichever profile Rider launches. Plain HTTP also
      // sidesteps the self-signed dev certificate entirely.
      '/api': {
        target: 'http://localhost:5249',
        changeOrigin: true,
      },
    },
  },
})
