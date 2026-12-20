import { expect, test, type Page } from '@playwright/test'
import { revisarAccesibilidad } from './accesibilidad'

const API = '**/api/campanas/NAV-ALMA-26/prospectos'

async function llenarYEnviar(page: Page) {
  await page.getByLabel('Nombre').fill('Laura Restrepo')
  await page.getByLabel('Correo').fill('laura.restrepo@correo.co')
  await page.getByLabel('Celular').fill('310 456 7890')
  await page.getByLabel(/Autorizo el tratamiento/).check()
  await page.getByRole('button', { name: 'Enviar' }).click()
}

async function sinDatosPersonales(page: Page) {
  await expect(page.getByLabel('Nombre')).toHaveValue('')
  await expect(page.getByLabel('Correo')).toHaveValue('')
  await expect(page.getByLabel('Celular')).toHaveValue('')
  await expect(page.getByLabel(/Autorizo el tratamiento/)).not.toBeChecked()
  const guardado = await page.evaluate(async () => ({
    local: Object.keys(localStorage),
    // vue-router guarda aquí la posición de desplazamiento de cada ruta.
    sesion: Object.keys(sessionStorage).filter((clave) => clave !== 'vue-router:scroll'),
    cookies: document.cookie,
    bases: (await indexedDB.databases()).length,
    contenido: JSON.stringify({ ...sessionStorage }),
  }))
  expect(guardado).toMatchObject({ local: [], sesion: [], cookies: '', bases: 0 })
  expect(guardado.contenido).not.toMatch(/laura|restrepo|310/i)
  expect(page.url()).not.toContain('laura')
}

test.beforeEach(({ page }) => page.goto('/campanas/NAV-ALMA-26/registro'))

test('vacío y con errores de validación', async ({ page }) => {
  await revisarAccesibilidad(page)
  await page.getByRole('button', { name: 'Enviar' }).click()
  await expect(page.getByLabel('Nombre')).toBeFocused()
  await expect(page.getByLabel('Correo')).toHaveAccessibleDescription(/correo válido/)
  await revisarAccesibilidad(page)
})

test('se completa solo con teclado', async ({ page }) => {
  await page.route(API, (ruta) => ruta.fulfill({ status: 201, json: {} }))
  await page.getByLabel('Nombre').focus()
  await page.keyboard.type('Laura Restrepo')
  await page.keyboard.press('Tab')
  await page.keyboard.type('laura.restrepo@correo.co')
  await page.keyboard.press('Tab')
  await page.keyboard.type('3104567890')
  await page.keyboard.press('Tab')
  await page.keyboard.press('Space')
  await page.keyboard.press('Tab')
  await expect(page.getByRole('button', { name: 'Enviar' })).toBeFocused()
  await page.keyboard.press('Enter')
  await expect(page.getByRole('status')).toContainText('Registro exitoso')
})

test('enviar con Enter desde un campo no pierde el foco', async ({ page }) => {
  await page.route(API, (ruta) => ruta.fulfill({ status: 201, json: {} }))
  await page.getByLabel('Nombre').fill('Laura Restrepo')
  await page.getByLabel(/Autorizo el tratamiento/).check()
  await page.getByLabel('Correo').fill('laura.restrepo@correo.co')
  await page.keyboard.press('Enter')
  await expect(page.getByRole('status')).toContainText('Registro exitoso')
  await expect(page.getByRole('button', { name: 'Enviar' })).toBeFocused()
})

for (const status of [200, 201])
  test(`con ${status} muestra el mismo mensaje y no deja datos`, async ({ page }) => {
    await page.route(API, (ruta) => ruta.fulfill({ status, json: { id: 1, facturable: status === 201, campanaOrigen: 'NAV-ALMA-26' } }))
    await llenarYEnviar(page)
    await expect(page.getByRole('status')).toHaveText('Registro exitoso. ¡Gracias!')
    await sinDatosPersonales(page)
    await revisarAccesibilidad(page)
  })

test('enviando', async ({ page }) => {
  let responder = () => {}
  const espera = new Promise<void>((resolver) => (responder = resolver))
  await page.route(API, async (ruta) => {
    await espera
    await ruta.fulfill({ status: 201, json: {} })
  })
  await llenarYEnviar(page)
  await expect(page.getByRole('button', { name: 'Enviando…' })).toBeVisible()
  await revisarAccesibilidad(page)

  // Cerrar durante el primer envío también debe pedir confirmación.
  const dialogo = page.waitForEvent('dialog')
  await page.close({ runBeforeUnload: true })
  expect((await dialogo).type()).toBe('beforeunload')
  await (await dialogo).dismiss()

  responder()
  await expect(page.getByRole('status')).toContainText('Registro exitoso')
})

test('muestra los errores de la API junto a cada campo', async ({ page }) => {
  await page.route(API, (ruta) => ruta.fulfill({
    status: 400,
    contentType: 'application/problem+json',
    json: { status: 400, errors: { celular: ['Celular rechazado por la API.'], codigoCampana: ['La campaña terminó el 31/01/2027.'] } },
  }))
  await llenarYEnviar(page)
  await expect(page.getByLabel('Celular')).toHaveAccessibleDescription(/Celular rechazado por la API/)
  await expect(page.getByLabel('Celular')).toBeFocused()
  await expect(page.getByRole('alert')).toHaveText('La campaña terminó el 31/01/2027.')
  await expect(page.getByLabel('Nombre')).toHaveValue('Laura Restrepo')
  await revisarAccesibilidad(page)
})

test('un rechazo que no se puede corregir limpia el formulario', async ({ page }) => {
  await page.route(API, (ruta) => ruta.fulfill({
    status: 400,
    contentType: 'application/problem+json',
    json: { status: 400, errors: { codigoCampana: ['La campaña terminó el 31/01/2027.'] } },
  }))
  await llenarYEnviar(page)
  await expect(page.getByRole('alert')).toHaveText('La campaña terminó el 31/01/2027.')
  await sinDatosPersonales(page)
})

test('si el envío pendiente se rechaza, no sigue diciendo que se reintentará', async ({ page }) => {
  let hayRed = false
  await page.route(API, (ruta) => hayRed
    ? ruta.fulfill({ status: 400, json: { status: 400, errors: { codigoCampana: ['La campaña terminó.'] } } })
    : ruta.abort('internetdisconnected'))
  await llenarYEnviar(page)
  const estado = page.getByRole('status')
  await expect(estado).toContainText('Pendiente de confirmar')
  hayRed = true
  await expect(estado).toContainText('fueron rechazados: 1', { timeout: 10_000 })
  await expect(estado).not.toContainText('Pendiente de confirmar')
  await expect(estado).not.toContainText('confirmados')
})

test('sin red queda pendiente, libera el formulario y reintenta con la misma clave', async ({ page }) => {
  const claves: (string | undefined)[] = []
  let hayRed = false
  await page.route(API, (ruta) => {
    claves.push(ruta.request().headers()['idempotency-key'])
    return hayRed ? ruta.fulfill({ status: 201, json: {} }) : ruta.abort('internetdisconnected')
  })
  await llenarYEnviar(page)

  const estado = page.getByRole('status')
  await expect(estado).toContainText('Pendiente de confirmar')
  await expect(estado).toContainText('Registros pendientes: 1')
  await expect(estado).not.toContainText('exitoso')
  await sinDatosPersonales(page)
  await revisarAccesibilidad(page)

  hayRed = true
  await expect(estado).not.toContainText('Registros pendientes', { timeout: 10_000 })
  await expect(estado).toHaveText('Los registros pendientes quedaron confirmados.')
  await revisarAccesibilidad(page)
  expect(claves.length).toBeGreaterThan(1)
  expect(new Set(claves).size).toBe(1)
})
