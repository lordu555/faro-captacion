import { createApp, h } from 'vue'
import { createRouter, createWebHistory, RouterView } from 'vue-router'
import PantallaInicio from './pantallas/PantallaInicio.vue'
import PantallaListado from './pantallas/PantallaListado.vue'
import PantallaRegistro from './pantallas/PantallaRegistro.vue'
import './estilos.css'

const NoEncontrada = { render: () => h('main', [h('h1', 'Página no encontrada')]) }

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: PantallaInicio, meta: { titulo: 'Inicio' } },
    { path: '/campanas/:codigo/registro', component: PantallaRegistro, props: true, meta: { titulo: 'Registro' } },
    { path: '/campanas/:codigo/prospectos', component: PantallaListado, props: true, meta: { titulo: 'Prospectos' } },
    { path: '/:resto(.*)*', component: NoEncontrada, meta: { titulo: 'Página no encontrada' } },
  ],
})

router.afterEach((ruta) => {
  document.title = [ruta.meta.titulo, ruta.params.codigo, 'Faro Digital'].filter(Boolean).join(' · ')
})

// La clave por ruta crea una pantalla limpia al cambiar de campaña.
createApp({ render: () => h(RouterView, { key: router.currentRoute.value.path }) }).use(router).mount('#app')
