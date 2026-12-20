import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import type { Envio, ResultadoEnvio } from '../api'
import { crearCola } from '../cola'

const envio = (clave: string): Envio => ({
  codigoCampana: 'NAV-ALMA-26',
  clave,
  versionPolitica: 'PTD-2026-11',
  datos: { nombre: 'Laura', correo: 'laura@correo.co', celular: '', aceptaPolitica: true },
})

beforeEach(() => vi.useFakeTimers())
afterEach(() => vi.useRealTimers())

it('reintenta con esperas crecientes y la misma clave hasta confirmar', async () => {
  const enviar = vi.fn<(e: Envio) => Promise<ResultadoEnvio>>()
    .mockResolvedValueOnce({ tipo: 'sinRespuesta' })
    .mockResolvedValueOnce({ tipo: 'sinRespuesta' })
    .mockResolvedValue({ tipo: 'registrado' })
  const cola = crearCola(enviar)

  cola.agregar(envio('a'))
  await vi.advanceTimersByTimeAsync(1_999)
  expect(enviar).toHaveBeenCalledTimes(0)
  await vi.advanceTimersByTimeAsync(1)
  expect(enviar).toHaveBeenCalledTimes(1)
  await vi.advanceTimersByTimeAsync(4_000)
  expect(enviar).toHaveBeenCalledTimes(2)
  expect(cola.pendientes.value).toBe(1)
  await vi.advanceTimersByTimeAsync(8_000)

  expect(cola.pendientes.value).toBe(0)
  expect(enviar.mock.calls.map(([e]) => e.clave)).toEqual(['a', 'a', 'a'])
  await vi.advanceTimersByTimeAsync(120_000)
  expect(enviar).toHaveBeenCalledTimes(3)
})

it('avisa que hay algo sin confirmar desde el primer intento', async () => {
  let responder = (_: ResultadoEnvio) => {}
  const enviar = vi.fn(() => new Promise<ResultadoEnvio>((resolver) => (responder = resolver)))
  const cola = crearCola(enviar)
  expect(cola.haySinConfirmar()).toBe(false)

  const primero = cola.enviarOEncolar(envio('a'))
  expect([cola.haySinConfirmar(), cola.pendientes.value]).toEqual([true, 0])
  responder({ tipo: 'sinRespuesta' })
  await primero
  expect([cola.haySinConfirmar(), cola.pendientes.value]).toEqual([true, 1])

  await vi.advanceTimersByTimeAsync(2_000)
  responder({ tipo: 'registrado' })
  await vi.advanceTimersByTimeAsync(0)
  expect([cola.haySinConfirmar(), cola.pendientes.value]).toEqual([false, 0])
})

it('un envío que sigue fallando no bloquea a los demás', async () => {
  const enviar = vi.fn(async (e: Envio): Promise<ResultadoEnvio> =>
    e.clave === 'malo' ? { tipo: 'sinRespuesta' } : { tipo: 'registrado' })
  const cola = crearCola(enviar)

  cola.agregar(envio('malo'))
  cola.agregar(envio('bueno'))
  await vi.advanceTimersByTimeAsync(6_000)

  expect(cola.pendientes.value).toBe(1)
  expect(enviar.mock.calls.map(([e]) => e.clave)).toContain('bueno')
})

it('un rechazo sale de la cola y se cuenta, sin reintentarse', async () => {
  const enviar = vi.fn(async (): Promise<ResultadoEnvio> => ({ tipo: 'rechazado', errores: {} }))
  const cola = crearCola(enviar)

  cola.agregar(envio('a'))
  await vi.advanceTimersByTimeAsync(60_000)

  expect(enviar).toHaveBeenCalledTimes(1)
  expect([cola.pendientes.value, cola.rechazados.value]).toEqual([0, 1])
})
