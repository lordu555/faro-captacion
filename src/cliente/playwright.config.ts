import { defineConfig } from '@playwright/test'

const navegadores = {
  chrome: { browserName: 'chromium' },
  edge: { browserName: 'chromium', channel: 'msedge' },
  firefox: { browserName: 'firefox' },
} as const

const tamanos = {
  escritorio: { viewport: { width: 1280, height: 800 } },
  tableta: { viewport: { width: 820, height: 1180 }, hasTouch: true },
}

export default defineConfig({
  testDir: 'e2e',
  fullyParallel: true,
  workers: 4,
  use: { baseURL: 'http://localhost:4173' },
  projects: Object.entries(navegadores).flatMap(([navegador, opciones]) =>
    Object.entries(tamanos).map(([tamano, pantalla]) => ({
      name: `${navegador}-${tamano}`,
      use: { ...opciones, ...pantalla },
    }))),
  webServer: { command: 'npm run build && npm run preview', port: 4173, timeout: 120_000 },
})
