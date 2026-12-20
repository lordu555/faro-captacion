import { expect, test } from '@playwright/test'
import { revisarAccesibilidad } from './accesibilidad'

test('la portada lleva al formulario y al listado de cada campaña', async ({ page }) => {
  await page.route(/\/api\//, (ruta) => ruta.fulfill({ json: { items: [], siguienteCursor: null } }))
  await page.goto('/')
  await revisarAccesibilidad(page)

  const campana = page.getByRole('navigation', { name: 'Temporada navideña' })
  await campana.getByRole('link', { name: 'Formulario' }).click()
  await expect(page).toHaveURL('/campanas/NAV-ALMA-26/registro')
  await expect(page.getByRole('heading', { name: 'Regístrate' })).toBeVisible()

  await page.goBack()
  await campana.getByRole('link', { name: 'Listado' }).click()
  await expect(page.getByRole('heading', { name: 'Prospectos de NAV-ALMA-26' })).toBeVisible()
})
