# Incidente del portal versión 1, noche del 27 de noviembre de 2026

## Resumen

Las consultas del listado recorrían la campaña completa. El refresco automático las multiplicó hasta ocupar las 100 conexiones a la base de datos, y los registros se quedaron sin conexión. Los reintentos de las tabletas, sin nada que los reconociera, produjeron registros dobles.

**Causa raíz:** el diseño de las consultas del listado, en la capa de acceso a datos del servidor. El cliente la amplificó.

En este documento, **[Hecho]** está en el registro e **[Inferencia]** se deduce de él.

## Qué pasó

| Hora | Evidencia | Papel |
|---|---|---|
| 19:00:05 | `ContarProspectos`: 288 ms y 41.220 lecturas, en cada carga | Causa raíz |
| 19:04:00 | 38 sesiones y 7,6 solicitudes/s (38 ÷ 5 s) | Carga del refresco |
| 19:06:12 | El conteo con `desde`: 1.944 ms y 612.400 lecturas | Causa raíz |
| 19:06:13 | Página 48.210: 6.380 ms, 2.402.118 lecturas, `Index Scan + Sort` | Causa raíz |
| 19:06:15 y 19:06:20 | `analista21` con 3 y luego 4 solicitudes en curso | Amplificador |
| 19:07:40 | Pool en 100/100 | Saturación |
| 19:07:41 | Un registro responde 500: no obtuvo conexión en 15 s | Contagio |
| 19:07:58 y 19:08:01 | Dos 201 para el mismo `correo_hash=9f1c27` | Duplicado |
| 19:09:00 | CPU de SQL al 97 %; 61 % de las esperas son `PAGEIOLATCH_SH` (leer páginas de disco) | Síntoma |
| 19:12:30 | p95 de registro de 31,2 s y 18 % de errores | Síntoma |

### Causa raíz: cada listado costaba según el tamaño de la campaña

- **Contaba todo en cada carga** con `SELECT COUNT(*)`.
- **Paginaba con `OFFSET`.** La página 48.210 salta 48.209 × 50 = 2.410.450 filas para devolver 50.
- **El índice no entregaba las filas en orden de fecha.** [Inferencia] El plan incluye un `Sort`, y agregar `desde` multiplica las lecturas del conteo por 15.

### Amplificador: el cliente pedía sin esperar

El listado se refrescaba cada 5 s aunque la respuesta anterior no hubiera llegado, también en pestañas ocultas: `analista07` acumuló 3.432 refrescos en segundo plano.

Con 7,6 solicitudes/s, 0,31 s por respuesta ocupan unas 2,4 conexiones a la vez. Con 8,9 s serían unas 68, una cifra orientativa porque 8,9 s es el p95 y no el promedio. A eso se suman unos 19 registros por segundo.

### Contagio: el registro se quedó sin conexiones

[Inferencia] Registro y listado compartían el pool: el registro falla por falta de conexión un segundo después de que el pool aparece lleno.

## Por qué hubo registros dobles

Son tres defectos distintos:

1. **Reintentos sin idempotencia (`9f1c27`).** La tableta dejó de esperar a los 10 s, pero el servidor siguió procesando. El reintento recibido a las 19:07:52 coincidió con el de las 19:07:41 aún en curso, y ambos terminaron en 201. La tableta solo mostró un éxito.
2. **Correo sin normalizar.** 2.870 correos repetidos por mayúsculas o espacios.
3. **Registro en dos campañas del mismo anunciante**, según el reclamo de Almacenes Andinos.

La lentitud hizo visible el primero, pero no creó ninguno: faltaba una restricción de unicidad.

## Hipótesis descartadas

| Hipótesis | Evidencia en contra | Solidez |
|---|---|---|
| El tiempo máximo de las consultas era corto | El error ocurre «prior to obtaining a connection», antes de ejecutar nada. La consulta más lenta registrada tardó 6,4 s, muy por debajo de 30 s | Fuerte |
| El pool era pequeño | Tras reiniciar pasó de 12 a 100 en unos 2 minutos: uno mayor también se llenaría | Media |
| Falló la red de las tabletas | El servidor respondió 500 por falta de conexiones | Fuerte para ese fallo |
| Hubo un pico de analistas | Las sesiones solo pasaron de 38 a 41 | Media |
| Solo fallaban las páginas profundas | La página 1 con `desde` tardó 1.980 ms | Fuerte |
| El código de la API era lento | 6.380 de los 6.410 ms de la petición son de SQL | Fuerte para esa petición |
| Fuga de conexiones | Las consultas lentas explican la saturación | Poco probable, no excluida |

## Por qué no funcionaron las medidas de Operación

- **Subir `CommandTimeout` de 30 a 120 s (19:10:02).** Limita cuánto puede ejecutarse una consulta, no cuánto se espera una conexión. Además, permite que una consulta lenta la retenga más tiempo. Dos minutos después la espera promedio había subido de 2,7 a 9,8 s.
- **Reiniciar el servicio (19:14:00).** Vació el pool, pero siguieron las mismas consultas y las mismas pestañas. A las 19:16:10 estaba otra vez en 100/100.

## Qué de este corte evita que se repita

| Problema | Solución | Dónde |
|---|---|---|
| Contar toda la campaña | Se pide una fila de más para saber si hay otra página | `ListarProspectos.cs` |
| `OFFSET` profundo | Cursor por fecha e id | `Repositorios.cs` (Infraestructura), `Cursor.cs` |
| Ordenar en cada consulta | Índice `IX_Prospecto_Listado`, ya ordenado y con todas las columnas | `FaroDbContext.cs` |
| Refrescos solapados y en segundo plano | Botón «Actualizar»; filtrar cancela la solicitud anterior, también en SQL | `PantallaListado.vue` |
| Reintento que duplica | `Idempotency-Key` e índice único | `RegistrarProspecto.cs`, `Repositorios.cs` (Infraestructura) |
| Mayúsculas, espacios y dos campañas | Único por anunciante y correo normalizado | `UX_Prospecto_Anunciante_Correo` |

### Comprobación

Lecturas lógicas en nuestra base, con 2,4 millones de prospectos y el índice nuevo en los tres casos:

| Consulta | Lecturas lógicas |
|---|---|
| `COUNT(*)` de la campaña | 44.892 |
| Página 48.210 con `OFFSET` | 43.726 |
| Página equivalente con cursor | 5 |

Se obtienen con `sql/lecturas.sql`. Varían un poco en cada medición porque `medir.ps1` agrega registros.

Un índice mejor reduce el costo de `OFFSET`, pero no lo elimina. Con registro y listado simultáneos al ritmo del incidente, el p95 más alto fue de 22,4 ms (detalle en el README).

**Riesgo que permanece:** registro y listado siguen compartiendo pool y servidor (ver `RIESGOS.md`).

## Qué no permite afirmar el registro

- **Que el registro se detuvo por completo durante media hora.** Hay registros exitosos a las 19:07:58 y 19:08:01, y 18 % de errores a las 19:12:30. Tampoco consta cuándo se recuperó.
- Cuántos registros se perdieron ni cuántos duplicados vienen de reintentos.
- Qué consulta ocupaba cada conexión.
- Cuántas pestañas estaban en segundo plano: solo consta una.

## Seguimiento recomendado

- Alertar por conexiones en uso, no solo por tiempo de respuesta.
- Revisar con el anunciante los duplicados ya facturados antes de migrar los datos: el índice único rechazará los repetidos.
