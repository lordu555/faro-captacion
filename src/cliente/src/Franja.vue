<script setup lang="ts">
defineProps<{ titulo: string }>()
</script>

<template>
  <div class="franja">
    <div class="contenido">
      <p class="marca">Faro Digital</p>
      <h1>{{ titulo }}</h1>
      <p><slot /></p>
    </div>
  </div>
</template>
