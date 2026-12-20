# Riesgos técnicos

Probabilidad e impacto son estimaciones propias: A (alta), M (media), B (baja).

| # | Riesgo | P | I | Qué lo reduce hoy | Qué haría después |
|---|---|---|---|---|---|
| R-01 | **El listado se publica sin autenticación.** El GET no la incluye porque ya existe fuera de este corte | M | A | Correo y celular enmascarados; punto de integración señalado en el código y en el README | Bloquear el despliegue si el endpoint no exige autorización |
| R-02 | **Se pierden envíos pendientes** si la tableta se recarga o se apaga sin red | M | A | Aviso antes de cerrar, también durante el primer envío, y contador de pendientes | Almacenamiento cifrado, con aprobación de privacidad |
| R-03 | **La tableta sugiere datos de otra persona** si no se desactivó el autorrelleno | M | A | Requisito documentado en el README | Administrar las tabletas de forma centralizada y verificarlo antes de cada activación |
| R-04 | **Se rechaza un envío en cola al cierre de la campaña**, incluso si ya estaba guardado y solo se perdió la respuesta | B | M | La tableta muestra cuántos fueron rechazados | Acordar con el negocio un margen de gracia |
| R-05 | **El registro público recibe envíos automáticos** con correos falsos, que se cobrarían | M | A | Validación de formato y unicidad | Límite por origen, acordado con operación porque muchas personas comparten red en una activación; verificación del correo |
| R-06 | **Se puede averiguar si un correo ya estaba registrado**: la API distingue 200 de 201 | M | M | La pantalla muestra el mismo mensaje | Proponer una respuesta única en la siguiente versión del contrato |
| R-07 | **El listado vuelve a afectar al registro**: comparten pool, CPU y disco | B | A | Consultas acotadas y cancelables, sin refresco automático | Separar los pools y, si hace falta, una réplica de lectura |
| R-08 | **Un reintento suma una interacción de más** si otro envío de la misma persona se intercala | B | B | El índice único impide otro cobro | Tabla de envíos |
| R-09 | **Falta prueba de autorizaciones posteriores**: solo se conserva la primera | M | M | Es la que respalda los datos guardados | Historial de autorizaciones |
| R-10 | **La hora de aceptación es posterior a la real** en los envíos que esperaron en cola | M | B | Es la hora del servidor, que la persona no puede alterar | Guardar también la hora declarada por la tableta, identificada como tal |
| R-11 | **La persona no puede leer la política** si no se configura `VITE_URL_POLITICA`: la especificación no incluye el documento | A | A | El formulario muestra el enlace cuando está configurado | Exigir la URL antes de publicar |
| R-12 | **Los datos se guardan sin cifrado de columna**, también dentro del índice del listado | B | A | Acceso solo desde la API | Cifrado en reposo y permisos mínimos para la cuenta de la API |
| R-13 | **Los tiempos medidos no representan producción**: todo corrió en un mismo equipo, sin red | M | M | Volumen y ritmo reales del incidente | Repetir la medición en un ambiente equivalente |
| R-14 | **La migración de la versión 1 falla por duplicados existentes** | A | M | Ninguno: queda fuera de este corte | Unificarlos antes de migrar, conservando la primera campaña |
| R-15 | **Un formulario abandonado a medias deja datos a la vista** de la siguiente persona en la tableta | M | M | Se limpia al enviar y ante un rechazo que no se puede corregir | Limpiarlo tras un tiempo sin uso, con un aviso previo como pide WCAG 2.2.1 |

R-01 y R-11 deben resolverse antes de publicar.
