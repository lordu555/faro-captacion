import type { DatosFormulario, Errores } from './validacion'

export interface Envio {
  codigoCampana: string
  /** Se repite en cada reintento para que el servidor reconozca el mismo envío. */
  clave: string
  datos: DatosFormulario
  versionPolitica: string
}

export type ResultadoEnvio =
  | { tipo: 'registrado' }
  | { tipo: 'rechazado'; errores: Errores }
  | { tipo: 'sinRespuesta' }

export interface Prospecto {
  id: number
  nombre: string
  correo: string
  celular: string | null
  fechaRegistro: string
  interacciones: number
}

export interface Pagina {
  items: Prospecto[]
  siguienteCursor: string | null
}

const ESPERA_MAXIMA_MS = 10_000
const ruta = (codigo: string) => `/api/campanas/${encodeURIComponent(codigo)}/prospectos`

/** Un fallo de red, la espera agotada o un 5xx no dicen si se guardó: los tres se pueden reintentar. */
export async function registrar(envio: Envio): Promise<ResultadoEnvio> {
  try {
    const respuesta = await fetch(ruta(envio.codigoCampana), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'Idempotency-Key': envio.clave },
      body: JSON.stringify({ ...envio.datos, versionPolitica: envio.versionPolitica }),
      signal: AbortSignal.timeout(ESPERA_MAXIMA_MS),
    })
    if (respuesta.ok) return { tipo: 'registrado' }
    if (respuesta.status >= 500) return { tipo: 'sinRespuesta' }
    return { tipo: 'rechazado', errores: await leerErrores(respuesta) }
  } catch {
    return { tipo: 'sinRespuesta' }
  }
}

export class ErrorListado extends Error {}

export async function listar(
  codigo: string,
  filtros: { desde: string; cursor: string | null },
  signal: AbortSignal,
): Promise<Pagina> {
  const parametros = new URLSearchParams()
  if (filtros.desde) parametros.set('desde', filtros.desde)
  if (filtros.cursor) parametros.set('cursor', filtros.cursor)

  const limite = AbortSignal.any([signal, AbortSignal.timeout(ESPERA_MAXIMA_MS)])
  const respuesta = await fetch(`${ruta(codigo)}?${parametros}`, { signal: limite })
  if (!respuesta.ok) {
    const errores = respuesta.status < 500 ? Object.values(await leerErrores(respuesta)) : []
    throw new ErrorListado(errores[0] ?? 'No pudimos cargar el listado. Intenta de nuevo.')
  }
  return respuesta.json()
}

async function leerErrores(respuesta: Response): Promise<Errores> {
  const problema = await respuesta.json().catch(() => ({}))
  if (problema.errors)
    return Object.fromEntries(
      Object.entries<string[]>(problema.errors).map(([campo, mensajes]) => [campo, mensajes[0] ?? '']),
    )
  return { general: problema.title ?? 'No pudimos procesar la solicitud.' }
}
