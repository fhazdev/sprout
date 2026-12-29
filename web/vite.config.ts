import { fileURLToPath } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import packageJson from './package.json' with { type: 'json' }

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // Sent to the API with every request.
  define: { __APP_VERSION__: JSON.stringify(packageJson.version) },
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5173,
    // CloudFront serves the web app and the API from one address, so local development does too.
    // The end-to-end tests set another address for it.
    proxy: { '/api': process.env.API_ADDRESS ?? 'http://localhost:5080' },
  },
  test: {
    environment: 'jsdom',
    // Playwright runs the tests in e2e/.
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: './src/test/setup.ts',
    coverage: {
      include: ['src/**/*.{ts,tsx}'],
      exclude: [
        'src/main.tsx',
        'src/test/**',
        'src/**/*.test.{ts,tsx}',
        'src/**/*.d.ts',
        'src/api/schema.ts',
      ],
      // Paths start at the repo root, which is where SonarQube looks for them.
      reporter: ['text', ['lcov', { projectRoot: '..' }]],
    },
  },
})
