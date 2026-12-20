<script setup lang="ts">
import { nextTick, reactive, ref, useTemplateRef, watch } from 'vue'
import type { Envio } from '../api'
import { cola } from '../cola'
import Franja from '../Franja.vue'
import { validar, type DatosFormulario, type Errores } from '../validacion'

const props = defineProps<{ codigo: string }>()

const versionPolitica = import.meta.env.VITE_VERSION_POLITICA
const urlPolitica = import.meta.env.VITE_URL_POLITICA

const vacio = (): DatosFormulario => ({ nombre: '', correo: '', celular: '', aceptaPolitica: false })
const campos = ['nombre', 'correo', 'celular', 'aceptaPolitica']

const datos = reactive(vacio())
const errores = ref<Errores>({})
const errorGeneral = ref('')
const aviso = ref('')
const confirmado = ref(false)
const enviando = ref(false)
const formulario = useTemplateRef('formulario')
const botonEnviar = useTemplateRef('botonEnviar')
let rechazadosAlEsperar = 0

async function enviar() {
  if (enviando.value) return
  aviso.value = ''
  errorGeneral.value = ''
  errores.value = validar(datos)
  if (Object.keys(errores.value).length > 0) return enfocarPrimerError()

  const envio: Envio = {
    codigoCampana: props.codigo,
    clave: crypto.randomUUID(),
    datos: { ...datos },
    versionPolitica,
  }
  // Al desactivar los campos se perdería el foco de quien envía con Enter.
  botonEnviar.value?.focus()
  enviando.value = true
  const resultado = await cola.enviarOEncolar(envio)
  enviando.value = false

  if (resultado.tipo === 'rechazado') return mostrarRechazo(resultado.errores)

  confirmado.value = resultado.tipo === 'registrado'
  if (confirmado.value) {
    // El mismo mensaje con 200 y 201, para no revelar si el correo ya estaba registrado.
    aviso.value = 'Registro exitoso. ¡Gracias!'
  } else {
    rechazadosAlEsperar = cola.rechazados.value
    aviso.value = 'Pendiente de confirmar. Lo reintentaremos automáticamente. No cierres esta página.'
  }
  Object.assign(datos, vacio())
}

// Cuando la cola termina, «Pendiente de confirmar» deja de ser cierto.
watch(cola.pendientes, (cantidad) => {
  const esperando = aviso.value !== '' && !confirmado.value
  if (cantidad > 0 || !esperando) return
  confirmado.value = cola.rechazados.value === rechazadosAlEsperar
  aviso.value = confirmado.value ? 'Los registros pendientes quedaron confirmados.' : ''
})

async function mostrarRechazo(recibidos: Errores) {
  const entradas = Object.entries(recibidos)
  errores.value = Object.fromEntries(entradas.filter(([campo]) => campos.includes(campo)))
  errorGeneral.value = entradas.filter(([campo]) => !campos.includes(campo)).map(([, mensaje]) => mensaje).join(' ')
  // Si la persona no puede corregir nada, sus datos no deben quedar en la tableta.
  if (Object.keys(errores.value).length === 0) Object.assign(datos, vacio())
  else await enfocarPrimerError()
}

async function enfocarPrimerError() {
  await nextTick()
  formulario.value?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
}

const describe = (campo: string, ayuda?: string) =>
  [ayuda, errores.value[campo] && `error-${campo}`].filter(Boolean).join(' ') || undefined
</script>

<template>
  <main class="angosta">
    <Franja titulo="Regístrate">Campaña {{ codigo }}. Los campos marcados con * son obligatorios.</Franja>

    <div class="contenido">
      <p v-if="errorGeneral" class="mensaje mensaje-error" role="alert">{{ errorGeneral }}</p>

      <form ref="formulario" novalidate @submit.prevent="enviar">
        <fieldset :disabled="enviando">
          <legend class="solo-lector">Tus datos</legend>

          <div class="campo">
            <label for="nombre">Nombre *</label>
            <input id="nombre" v-model="datos.nombre" autocomplete="name" required
              :aria-invalid="!!errores.nombre" :aria-describedby="describe('nombre')" />
            <p v-if="errores.nombre" id="error-nombre" class="error">{{ errores.nombre }}</p>
          </div>

          <div class="campo">
            <label for="correo">Correo *</label>
            <input id="correo" v-model="datos.correo" type="email" autocomplete="email" required
              :aria-invalid="!!errores.correo" :aria-describedby="describe('correo')" />
            <p v-if="errores.correo" id="error-correo" class="error">{{ errores.correo }}</p>
          </div>

          <div class="campo">
            <label for="celular">Celular</label>
            <p id="ayuda-celular" class="ayuda">Opcional. 10 dígitos, empieza por 3.</p>
            <input id="celular" v-model="datos.celular" type="tel" autocomplete="tel-national"
              :aria-invalid="!!errores.celular" :aria-describedby="describe('celular', 'ayuda-celular')" />
            <p v-if="errores.celular" id="error-celular" class="error">{{ errores.celular }}</p>
          </div>

          <div class="campo">
            <div class="casilla">
              <input id="aceptaPolitica" v-model="datos.aceptaPolitica" type="checkbox" required
                :aria-invalid="!!errores.aceptaPolitica" :aria-describedby="describe('aceptaPolitica')" />
              <label for="aceptaPolitica">
                Autorizo el tratamiento de mis datos personales según la política, versión {{ versionPolitica }} *
              </label>
            </div>
            <a v-if="urlPolitica" :href="urlPolitica" target="_blank" rel="noopener">
              Leer la política (se abre en otra pestaña)
            </a>
            <p v-if="errores.aceptaPolitica" id="error-aceptaPolitica" class="error">{{ errores.aceptaPolitica }}</p>
          </div>
        </fieldset>

        <button ref="botonEnviar" type="submit" class="principal" :aria-disabled="enviando">{{ enviando ? 'Enviando…' : 'Enviar' }}</button>
      </form>

      <div role="status">
        <p v-if="enviando" class="solo-lector">Enviando</p>
        <p v-if="aviso" class="mensaje" :class="confirmado ? 'mensaje-exito' : 'mensaje-espera'">{{ aviso }}</p>
        <p v-if="cola.pendientes.value > 0">Registros pendientes: {{ cola.pendientes.value }}</p>
        <p v-if="cola.rechazados.value > 0" class="mensaje mensaje-error">
          Registros pendientes que fueron rechazados: {{ cola.rechazados.value }}. Avisa a la persona encargada.
        </p>
      </div>
    </div>
  </main>
</template>
