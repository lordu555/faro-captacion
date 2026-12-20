<script setup lang="ts">
import { onBeforeUnmount, ref } from 'vue'
import { ErrorListado, listar, type Pagina } from '../api'
import Franja from '../Franja.vue'

const props = defineProps<{ codigo: string }>()

const desdeEscrito = ref('')
const desdeAplicado = ref('')
const pagina = ref<Pagina | null>(null)
const cargando = ref(false)
const error = ref('')
const actualizado = ref('')
// Cursor con el que se pidió cada página visitada; null es la primera.
const visitados = ref<(string | null)[]>([null])

let solicitud: AbortController | undefined

async function cargar(cursores: (string | null)[]) {
  solicitud?.abort()
  const actual = (solicitud = new AbortController())
  cargando.value = true
  error.value = ''
  try {
    const filtros = { desde: desdeAplicado.value, cursor: cursores.at(-1) ?? null }
    const recibida = await listar(props.codigo, filtros, actual.signal)
    if (actual !== solicitud) return
    pagina.value = recibida
    visitados.value = cursores
    actualizado.value = new Date().toLocaleTimeString('es-CO', { timeZone: 'America/Bogota', timeStyle: 'short' })
  } catch (e) {
    if (actual !== solicitud) return
    pagina.value = null
    error.value = e instanceof ErrorListado
      ? e.message
      : 'No pudimos cargar el listado. Revisa la conexión e intenta de nuevo.'
  }
  cargando.value = false
}

function filtrar() {
  desdeAplicado.value = desdeEscrito.value
  cargar([null])
}

// Sin refresco automático: solo se consulta cuando el analista lo pide y nunca dos veces a la vez.
function actualizar() {
  if (!cargando.value) cargar([null])
}
function siguiente() {
  if (!cargando.value && pagina.value?.siguienteCursor) cargar([...visitados.value, pagina.value.siguienteCursor])
}
function anterior() {
  if (!cargando.value && visitados.value.length > 1) cargar(visitados.value.slice(0, -1))
}

const formato = new Intl.DateTimeFormat('es-CO', { timeZone: 'America/Bogota', dateStyle: 'medium', timeStyle: 'short' })

onBeforeUnmount(() => solicitud?.abort())
cargar([null])
</script>

<template>
  <main>
    <Franja :titulo="`Prospectos de ${codigo}`">Personas cuyo primer registro llegó por esta campaña.</Franja>

    <div class="contenido">
      <form class="filtros" @submit.prevent="filtrar">
        <div>
          <label for="desde">Registrados desde</label>
          <input id="desde" v-model="desdeEscrito" type="date" />
        </div>
        <button type="submit">Filtrar</button>
        <button type="button" class="secundario" :aria-disabled="cargando" @click="actualizar">Actualizar</button>
      </form>

      <div role="status">
        <p v-if="cargando">Cargando prospectos…</p>
        <template v-else-if="pagina && pagina.items.length === 0">
          <p v-if="desdeAplicado">Nadie se ha registrado desde esa fecha. Prueba con una anterior.</p>
          <p v-else>Esta campaña aún no tiene prospectos. Aparecerán aquí cuando alguien se registre.</p>
        </template>
        <p v-else-if="pagina">Página {{ visitados.length }}, actualizada a las {{ actualizado }}</p>
      </div>
      <p v-if="error" class="mensaje mensaje-error" role="alert">{{ error }}</p>

      <template v-if="pagina && pagina.items.length > 0">
        <div class="tabla" role="region" aria-label="Listado de prospectos" tabindex="0" :aria-busy="cargando">
          <table>
            <caption>Del más reciente al más antiguo, en hora de Bogotá</caption>
            <thead>
              <tr>
                <th scope="col">Nombre</th>
                <th scope="col">Correo</th>
                <th scope="col">Celular</th>
                <th scope="col">Registro</th>
                <th scope="col" class="numero">Interacciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="prospecto in pagina.items" :key="prospecto.id">
                <th scope="row">{{ prospecto.nombre }}</th>
                <td>{{ prospecto.correo }}</td>
                <td>{{ prospecto.celular ?? 'Sin celular' }}</td>
                <td>{{ formato.format(new Date(prospecto.fechaRegistro)) }}</td>
                <td class="numero">{{ prospecto.interacciones }}</td>
              </tr>
            </tbody>
          </table>
        </div>

        <nav class="paginas" aria-label="Paginación">
          <button type="button" class="secundario" :aria-disabled="cargando || visitados.length === 1" @click="anterior">
            Anterior
          </button>
          <button type="button" class="secundario" :aria-disabled="cargando || !pagina.siguienteCursor" @click="siguiente">
            Siguiente
          </button>
        </nav>
      </template>
    </div>
  </main>
</template>
