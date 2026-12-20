# Guía: agregar el campo opcional «ciudad»

Al terminar, el formulario pedirá la ciudad, la API la guardará y el listado la mostrará. Quien use hoy la API sin enviarla debe seguir funcionando igual.

## Reglas para no romper a nadie

1. **Opcional en la petición.** Si falta, se guarda como nulo y se responde igual que hoy.
2. **Solo se agrega en la respuesta.** No se renombra, quita ni cambia de tipo ningún campo.
3. **La columna admite nulos.** Los prospectos existentes no tienen ciudad.
4. **Se publica en orden: base de datos, API y cliente.** La API actual funciona con una columna de más; la nueva no funciona si la columna no existe.

Supuesto de esta guía: texto libre de hasta 60 caracteres. Si el negocio prefiere una lista cerrada, cambia la validación del paso 2.

## Paso 1. Dominio y base de datos

En `src/Dominio/Prospecto.cs`:

1. Agrega la propiedad después de `Celular`:

```csharp
public string? Ciudad { get; private init; }
```

2. En `Nuevo`, agrega el parámetro `string? ciudad` justo después de `string? celular`, y asígnalo:

```csharp
Ciudad = ciudad,
```

En `src/Infraestructura/FaroDbContext.cs`, junto a las demás propiedades de Prospecto:

```csharp
prospecto.Property(p => p.Ciudad).HasMaxLength(60);
```

En el mismo archivo, agrega `p.Ciudad` a las columnas incluidas de `IX_Prospecto_Listado`. Sin esto, el listado tendría que ir a la tabla por cada fila:

```csharp
.IncludeProperties(p => new { p.Nombre, p.CorreoNormalizado, p.Celular, p.Interacciones, p.Ciudad })
```

La migración se crea al final del paso 2, cuando el código ya compila.

## Paso 2. Aplicación e infraestructura

En `src/Aplicacion/ValidadorRegistro.cs`:

1. Agrega el campo **al final** de los dos `record`:

```csharp
public record SolicitudRegistro(
    string? Nombre, string? Correo, string? Celular, bool? AceptaPolitica, string? VersionPolitica, string? Ciudad = null);

public record DatosRegistro(string Nombre, string Correo, string? Celular, string VersionPolitica, string? Ciudad);
```

2. Valídalo antes del `return` e inclúyelo en el resultado:

```csharp
var ciudad = string.IsNullOrWhiteSpace(solicitud.Ciudad) ? null : solicitud.Ciudad.Trim();
if (ciudad?.Length > 60)
    errores["ciudad"] = ["La ciudad no puede superar 60 caracteres."];

return (new DatosRegistro(nombre, correo, celular, version, ciudad), errores);
```

En `src/Aplicacion/RegistrarProspecto.cs`, pasa `datos.Ciudad` a `Prospecto.Nuevo`, después de `datos.Celular`.

En `src/Aplicacion/Repositorios.cs`, agrega `string? Ciudad` **al final** de `FilaProspecto`.

En `src/Infraestructura/Repositorios.cs`, en `LeerAsync`, agrega `p.Ciudad` como último argumento de `new FilaProspecto(...)`. No la agregues a `SumarInteraccionAsync`: un reenvío no cambia los datos originales (D-12 en `DECISIONES.md`).

`src/Api` no cambia: recibe y devuelve esos mismos `record`.

Crea la migración. Sin ella, las pruebas del servidor fallan con `PendingModelChangesWarning`:

```powershell
docker compose run --rm --build migracion AgregaCiudad
```

Ábrela y comprueba que agrega la columna con `nullable: true` y que recrea el índice.

> **Cuidado en producción:** recrear el índice en una tabla de millones de filas puede bloquear los registros. Hazlo fuera de horas de campaña o, si la edición de SQL Server lo permite, con `ONLINE = ON`.

## Paso 3. Cliente

1. `src/cliente/src/validacion.ts`: agrega `ciudad: string` a `DatosFormulario` y la misma regla que en el servidor:

```ts
if (datos.ciudad.trim().length > 60) errores.ciudad = 'La ciudad no puede superar 60 caracteres.'
```

2. `src/cliente/src/pantallas/PantallaRegistro.vue`: agrega `ciudad: ''` en `vacio()`, `'ciudad'` en `campos` y este bloque después del celular:

```html
<div class="campo">
  <label for="ciudad">Ciudad</label>
  <p id="ayuda-ciudad" class="ayuda">Opcional.</p>
  <input id="ciudad" v-model="datos.ciudad" autocomplete="address-level2"
    :aria-invalid="!!errores.ciudad" :aria-describedby="describe('ciudad', 'ayuda-ciudad')" />
  <p v-if="errores.ciudad" id="error-ciudad" class="error">{{ errores.ciudad }}</p>
</div>
```

3. `src/cliente/src/api.ts`: agrega `ciudad: string | null` a `Prospecto`.
4. `src/cliente/src/pantallas/PantallaListado.vue`: agrega el encabezado `Ciudad` y la celda `{{ prospecto.ciudad ?? 'Sin ciudad' }}`.

TypeScript señalará los datos de prueba a los que les falte `ciudad`; agrégales `ciudad: ''`.

## Paso 4. Pruebas

Las pruebas actuales del servidor **no envían `ciudad`**: si siguen pasando sin cambiarlas, la compatibilidad se mantiene. Agrega estos casos:

| Caso | Resultado esperado |
|---|---|
| Sin `ciudad` | 201 y `ciudad: null` en el listado |
| `"  Bogotá  "` | Se guarda `Bogotá` |
| Solo espacios | Se guarda como nulo |
| 61 caracteres | 400 en `ciudad` |
| Reenvío con otra ciudad | Se conserva la original |

En `e2e/registro.spec.ts`, la prueba de teclado necesita un `Tab` más entre el celular y la casilla.

```powershell
./probar.ps1
```

## Paso 5. Publicar

1. Aplica la migración y comprueba que la API actual sigue respondiendo.
2. Publica la API y comprueba un registro **sin** `ciudad`.
3. Publica el cliente.

Si algo falla, vuelve a la versión anterior del cliente o de la API. No hace falta quitar la columna.

## Lista de revisión

- [ ] La columna y los campos nuevos admiten nulos.
- [ ] Las pruebas anteriores del servidor pasan sin modificarlas.
- [ ] La validación es igual en cliente y servidor.
- [ ] El índice del listado incluye la columna.
- [ ] La ciudad no aparece en logs ni en URL.
