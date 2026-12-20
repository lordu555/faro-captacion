<script setup lang="ts">
import Franja from '../Franja.vue'

// Accesos directos a cada campaña. No hay un endpoint que liste campañas: son las de la especificación.
const campanas = [
  { codigo: 'NAV-ALMA-26', nombre: 'Temporada navideña', inicio: '2026-12-01', fin: '2027-01-31' },
  { codigo: 'HOG-ALMA-26', nombre: 'Hogar y decoración', inicio: '2026-12-05', fin: '2027-03-31' },
  { codigo: 'FIB-CONE-26', nombre: 'Fibra hogar 600 megas', inicio: '2026-10-01', fin: '2027-03-31' },
  { codigo: 'BF-ALMA-26', nombre: 'Black Friday Almacenes Andinos', inicio: '2026-11-20', fin: '2026-11-30' },
]

// en-CA produce AAAA-MM-DD, que se puede comparar como texto.
const hoy = new Date().toLocaleDateString('en-CA', { timeZone: 'America/Bogota' })
const fecha = (dia: string) => dia.split('-').reverse().join('/')
</script>

<template>
  <main>
    <Franja titulo="Captación de prospectos">Elige una campaña para registrar a una persona o ver su listado.</Franja>

    <div class="contenido">
      <ul class="campanas">
        <li v-for="campana in campanas" :key="campana.codigo">
          <div>
            <h2>{{ campana.nombre }}</h2>
            <p class="ayuda">{{ campana.codigo }}, del {{ fecha(campana.inicio) }} al {{ fecha(campana.fin) }}</p>
            <p v-if="campana.fin < hoy"><strong>Terminada: ya no recibe registros.</strong></p>
          </div>
          <nav :aria-label="campana.nombre">
            <RouterLink class="boton secundario" :to="`/campanas/${campana.codigo}/registro`">Formulario</RouterLink>
            <RouterLink class="boton secundario" :to="`/campanas/${campana.codigo}/prospectos`">Listado</RouterLink>
          </nav>
        </li>
      </ul>
    </div>
  </main>
</template>
