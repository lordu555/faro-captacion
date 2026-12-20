import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vitest/config'

const proxy = { '/api': process.env.API_URL ?? 'http://localhost:5088' }

export default defineConfig({
  plugins: [vue()],
  server: { proxy },
  preview: { proxy },
  test: { environment: 'jsdom', include: ['src/**/*.test.ts'] },
})
