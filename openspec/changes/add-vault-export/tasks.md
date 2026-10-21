# Tasks

> Convención SDD+TDD: en cada slice de comportamiento, el test (rojo) va ANTES del
> código (verde). La verificación integral API+navegador es ÚNICA, al final (grupo 7).

## 1. Configuración y puerto del vault

- [ ] 1.1 Crear `VaultSettings` (Options, sección `"Vault"`, `InboxPath`, `IsConfigured`
  = ruta no vacía y escribible) y registrarla en `Infrastructure.DependencyInjection`
  igual que `GoogleSettings`; añadir ejemplo con placeholder en appsettings. Verificar:
  test unitario de `IsConfigured` (vacío → false; ruta → true) y el proyecto compila.
- [ ] 1.2 (test rojo) Escribir test de integración de `IVaultWriter`/`FileSystemVaultWriter`
  sobre una carpeta temporal: escritura atómica (el `.md` final solo aparece tras el
  `rename`; el temporal NO tiene extensión `.md`) y limpieza best-effort de un archivo
  previo que tolera que ya no exista.
- [ ] 1.3 (verde) Implementar el puerto `IVaultWriter` (Application) y
  `FileSystemVaultWriter` (Infrastructure, `System.IO`) hasta que pase 1.2; registrar en DI.

## 2. Esquema de datos (migración única)

- [ ] 2.1 Agregar `Note.IsReference` (bool, default false), `Subject.CourseUrl` (texto
  nullable), `VideoReference.VideoLocation` (texto nullable) y la entidad `VaultExport`
  (`SourceKind`, `SourceId`, `OriginId`, `ExportHash`, `FileName`, `ExportedAt`) con su
  configuración en `ChunkerDbContext`. Verificar: el proyecto compila.
- [ ] 2.2 Generar la migración de EF Core (sin backfill) y verificar que aplica sobre una
  base de prueba descartable creando las tres columnas y la tabla `VaultExports`
  (test de migración o `dotnet ef database update` contra base aislada).

## 3. Exportador de markdown puro (`VaultSourceWriter`)

- [ ] 3.1 (test rojo) `recalled-chunk`: frontmatter con `type: source`, `origin: chunker`,
  `origin_id: chunker-<Note.Id>`, `lang: und`, `status: undistilled`; `## Content`;
  `## Metaphor` si hay; `## Q&A` como lista inerte `id: chunker-<Card.Id completo>` + Q + A,
  SIN `#flashcards`/`::`/`^`; `course_url` presente solo si la materia lo tiene.
- [ ] 3.2 (verde) Implementar la rama `recalled-chunk` de `VaultSourceWriter.Generate`
  (clase estática pura) hasta que pase 3.1.
- [ ] 3.3 (test rojo) `reference` (nota con `IsReference = true`): frontmatter equivalente
  con `source_kind: reference`, `## Content` y `## References` opcional, SIN `## Q&A` ni
  `## Metaphor`.
- [ ] 3.4 (verde) Implementar la rama `reference` hasta que pase 3.3.
- [ ] 3.5 (test rojo→verde) Nombre de archivo saneado (`/ \ : * ? " < > |`) con sufijo por
  clase: `<Título> (source).md` / `<Título> (reference).md`. Verificar con test del nombre.

## 4. Servicio de exportación (compuerta + hash + idempotencia)

- [ ] 4.1 (test rojo) Compuerta: todas las tarjetas aprobadas → exportable; 0 tarjetas →
  exportable; alguna sin aprobar → no exportable.
- [ ] 4.2 (verde) Implementar `CanExport(note)` en `VaultExportService` hasta pasar 4.1.
- [ ] 4.3 (test rojo) `ExportHash` determinista y canónico: misma nota → mismo hash; cambia
  si cambia una tarjeta (editar/agregar/borrar), un tag, `course_url`, metáfora o cuerpo;
  independiente del orden de tags/tarjetas/links.
- [ ] 4.4 (verde) Implementar `ComputeExportHash` (serialización canónica + SHA-256) hasta
  pasar 4.3.
- [ ] 4.5 (test rojo) Idempotencia (con doble de `IVaultWriter`): primer export escribe y
  crea fila `VaultExport`; reexport sin cambios = no reescribe; reexport con cambios =
  reescribe mismo `origin_id`; cambio de título = escribe nuevo nombre y limpia el viejo.
- [ ] 4.6 (verde) Implementar la orquestación de `VaultExportService` (compuerta → generar →
  hash → comparar → escribir/omitir → upsert fila) y registrarlo en
  `Application.DependencyInjection`; pasar 4.5.
- [ ] 4.7 (test rojo→verde) Estado de exportación (nunca exportada / al día / con cambios)
  derivado de comparar el hash actual contra `VaultExport.ExportHash`.

## 5. API

- [ ] 5.1 (test rojo) `POST /notes/{id}/vault-export`: dispara y deposita si es exportable y
  hay ruta; responde error claro si la compuerta está cerrada o falta configurar la ruta.
- [ ] 5.2 (verde) Implementar el endpoint hasta pasar 5.1.
- [ ] 5.3 (test rojo→verde) Exponer el estado de exportación en el modelo de lectura de la
  nota para que la lista/hub lo muestre sin una llamada extra por nota.

## 6. Frontend y documentación

- [ ] 6.1 Acción "Exportar al vault" por nota según los tres estados (botón si exportable;
  "✓ en el vault (fecha)" al día; "Reexportar" con cambios); exportar NO suma a
  rachas/stats/pomodoros. Verificar: estados visibles según el estado devuelto por la API.
- [ ] 6.2 UI para llenar `course_url` de la materia y marcar una nota como referencia
  (`IsReference`); aviso de "no configurado" en Chunker cuando falte, nunca en el `.md`.
  Verificar: guardar y reflejar ambos campos.
- [ ] 6.3 Añadir a `GLOSARIO.md` los términos nuevos (VaultExport, source_kind
  recalled-chunk/reference, course_url, video_location, IsReference) y una nota en
  `ESTADO-DEL-SISTEMA.md` sobre el puente de exportación (Fase 1). Verificar: términos
  presentes y coherentes con el contrato.

## 7. Verificación final (única: API + navegador)

- [ ] 7.1 Verificación integral sobre base aislada/descartable con datos de prueba
  (`*@test.local`, materias/notas `[TEST]`): configurar ruta de inbox temporal, crear una
  nota verificada y exportarla (recalled-chunk), marcar otra como reference y exportarla,
  modificar y reexportar (mismo `origin_id`, archivo actualizado), comprobar escritura
  atómica y los tres estados en la UI. Limpiar los datos de prueba al cerrar. Nunca tocar
  la base real.
