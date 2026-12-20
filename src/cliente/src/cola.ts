import { readonly, ref } from 'vue'
import { registrar, type Envio, type ResultadoEnvio } from './api'

const ESPERAS_MS = [2_000, 4_000, 8_000, 16_000, 30_000]

/**
 * Envíos sin confirmar. Viven solo en memoria: nada se escribe en la tableta.
 * Hacia afuera solo se exponen cantidades, nunca los datos.
 */
export function crearCola(enviar: (envio: Envio) => Promise<ResultadoEnvio> = registrar) {
  const envios: Envio[] = []
  const pendientes = ref(0)
  const rechazados = ref(0)
  let intento = 0
  let temporizador: ReturnType<typeof setTimeout> | undefined
  let procesando = false
  let primerosEnCurso = 0

  /** Primer intento. Si no hay respuesta, el envío pasa a la cola. */
  async function enviarOEncolar(envio: Envio) {
    primerosEnCurso++
    const resultado = await enviar(envio)
    primerosEnCurso--
    if (resultado.tipo === 'sinRespuesta') agregar(envio)
    return resultado
  }

  const haySinConfirmar = () => primerosEnCurso > 0 || envios.length > 0

  function agregar(envio: Envio) {
    envios.push(envio)
    pendientes.value = envios.length
    if (!procesando && temporizador === undefined) programar()
  }

  function programar() {
    const espera = ESPERAS_MS[Math.min(intento, ESPERAS_MS.length - 1)]
    temporizador = setTimeout(procesar, espera)
  }

  async function procesar() {
    if (procesando) return
    clearTimeout(temporizador)
    temporizador = undefined
    procesando = true

    while (envios.length > 0) {
      const envio = envios[0]!
      const resultado = await enviar(envio)
      envios.shift()
      if (resultado.tipo === 'sinRespuesta') {
        // Pasa al final para que un envío con problemas no bloquee a los demás.
        envios.push(envio)
        intento++
        break
      }
      intento = 0
      if (resultado.tipo === 'rechazado') rechazados.value++
      pendientes.value = envios.length
    }

    procesando = false
    if (envios.length > 0) programar()
  }

  return {
    pendientes: readonly(pendientes),
    rechazados: readonly(rechazados),
    agregar,
    enviarOEncolar,
    haySinConfirmar,
    reintentarAhora: procesar,
  }
}

export const cola = crearCola()

window.addEventListener('online', () => cola.reintentarAhora())
window.addEventListener('beforeunload', (evento) => {
  if (cola.haySinConfirmar()) evento.preventDefault()
})
