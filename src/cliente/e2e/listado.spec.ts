import { expect, test, type Page } from '@playwright/test'
import { revisarAccesibilidad } from './accesibilidad'

const API = /\/api\/campanas\/NAV-ALMA-26\/prospectos/
const fila = (id: number, nombre: string, celular: string | null = '•••••••890') =>
  ({ id, nombre, correo: 'l•••@correo.co', celular, fechaRegistro: '2026-12-11T01:00:00Z', interacciones: 2 })

const abrir = (page: Page) => page.goto('/campanas/NAV-ALMA-26/prospectos')

test('pagina hacia adelante y hacia atrás, en hora de Bogotá', async ({ page }) => {
  await page.route(API, (ruta) => {
    const cursor = new URL(ruta.request().url()).searchParams.get('cursor')
    return ruta.fulfill({ json: cursor === 'dos'
      ? { items: [fila(1, 'Laura Restrepo', null)], siguienteCursor: null }
      : { items: [fila(2, 'Valentina Ruiz')], siguienteCursor: 'dos' } })
  })
  await abrir(page)
  await expect(page.getByRole('row', { name: /Valentina Ruiz/ })).toContainText(/10\/12\/2026,? 8:00/)
  await revisarAccesibilidad(page)

  await page.getByRole('button', { name: 'Siguiente' }).click()
  await expect(page.getByRole('row', { name: /Laura Restrepo/ })).toContainText('Sin celular')
  await expect(page.getByRole('status')).toContainText('Página 2')

  await page.getByRole('button', { name: 'Anterior' }).click()
  await expect(page.getByRole('row', { name: /Valentina Ruiz/ })).toBeVisible()
})

test('cargando y vacío', async ({ page }) => {
  let responder = () => {}
  const espera = new Promise<void>((resolver) => (responder = resolver))
  await page.route(API, async (ruta) => {
    await espera
    await ruta.fulfill({ json: { items: [], siguienteCursor: null } })
  })
  await abrir(page)
  await expect(page.getByRole('status')).toHaveText('Cargando prospectos…')
  await revisarAccesibilidad(page)
  responder()
  await expect(page.getByRole('status')).toHaveText(/Esta campaña aún no tiene prospectos/)
  await revisarAccesibilidad(page)

  await page.getByLabel('Registrados desde').fill('2026-12-11')
  await page.getByRole('button', { name: 'Filtrar' }).click()
  await expect(page.getByRole('status')).toHaveText(/Nadie se ha registrado desde esa fecha/)
})

test('muestra el error y permite actualizar', async ({ page }) => {
  let falla = true
  await page.route(API, (ruta) => falla
    ? ruta.fulfill({ status: 500 })
    : ruta.fulfill({ json: { items: [fila(1, 'Laura Restrepo')], siguienteCursor: null } }))
  await abrir(page)
  await expect(page.getByRole('alert')).toContainText('No pudimos cargar el listado')
  await revisarAccesibilidad(page)
  falla = false
  await page.getByRole('button', { name: 'Actualizar' }).click()
  await expect(page.getByRole('row', { name: /Laura Restrepo/ })).toBeVisible()
  await expect(page.getByRole('alert')).toHaveCount(0)
})

test('si no hay respuesta, deja de cargar y permite actualizar', async ({ page }) => {
  // Acorta la espera máxima de 10 s para no alargar la prueba.
  await page.addInitScript(() => {
    const original = AbortSignal.timeout.bind(AbortSignal)
    AbortSignal.timeout = () => original(500)
  })
  let responde = false
  await page.route(API, (ruta) => {
    if (responde) return ruta.fulfill({ json: { items: [fila(1, 'Laura Restrepo')], siguienteCursor: null } })
  })
  await abrir(page)
  await expect(page.getByRole('alert')).toContainText('Revisa la conexión')
  responde = true
  await page.getByRole('button', { name: 'Actualizar' }).click()
  await expect(page.getByRole('row', { name: /Laura Restrepo/ })).toBeVisible()
})

test('filtra desde la primera página y no se refresca solo', async ({ page }) => {
  const consultas: string[] = []
  await page.clock.install()
  await page.route(API, (ruta) => {
    consultas.push(new URL(ruta.request().url()).search)
    return ruta.fulfill({ json: { items: [fila(1, 'Laura Restrepo')], siguienteCursor: 'dos' } })
  })
  await abrir(page)
  await page.getByRole('button', { name: 'Siguiente' }).click()
  await expect(page.getByRole('status')).toContainText('Página 2')
  await page.getByLabel('Registrados desde').fill('2026-12-11')
  await page.getByRole('button', { name: 'Filtrar' }).click()
  await expect(page.getByRole('status')).toContainText('Página 1')

  await page.clock.runFor(120_000)
  expect(consultas).toEqual(['', '?cursor=dos', '?desde=2026-12-11'])
})
