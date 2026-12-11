# Tareas: 017-blazor-delete-property

**Entrada**: `specs/017-blazor-delete-property/spec.md` y `plan.md`

**Pruebas**: Se autoriza una prueba HTTP con SQLite en backend para verificar status, ausencia de cuerpo, validación y persistencia, aspectos que una prueba unitaria aislada no observa. La validación de interfaz será manual y mediante compilación/pruebas existentes; no se añade infraestructura de pruebas de componentes.

## Fase 1: Preparación de la iniciativa

- [X] T001 [GOV] Cambiar `.specify/feature.json` para activar `specs/017-blazor-delete-property` y verificar que los tres artefactos canónicos están completos antes de implementar código.

## Fase 2: Backend — eliminación por identificador

- [X] T002 Implementar el slice vertical `DeleteProperty` en `app/backend/src/RealtorApi/Features/Properties/DeleteProperty/` con validación UUID canónico, eliminación física, logging estructurado, 204 sin cuerpo, 400 y 404; traducir `DbUpdateConcurrencyException` del borrado a 404.
- [X] T003 Agregar `app/backend/tests/RealtorApiTests/Features/Properties/DeletePropertyEndpointTests.cs` (o ubicación equivalente según convención existente) para probar UUID inválido, inexistente, éxito sin cuerpo, segunda eliminación, detalle/listado posterior, aislamiento de otras propiedades y dos solicitudes concurrentes.
- [X] T004 Verificar el acceso anónimo y la inclusión/publicación de `DELETE /api/properties/{id}` en el contrato OpenAPI; actualizar el documento versionado si el flujo existente lo requiere.

## Fase 3: Frontend — acción confirmada desde el listado

- [X] T005 Añadir el método DELETE sin cuerpo a `app/frontend/src/RealtorWeb/Services/Api/Properties/IPropertiesApi.cs` con Refit.
- [X] T006 Agregar la acción Eliminar y callback en `app/frontend/src/RealtorWeb/Features/Properties/List/PropertyCard.razor`; conectar cada tarjeta con el controlador del listado.
- [X] T007 Implementar en `PropertyList` confirmación explícita, prevención de solicitudes repetidas, llamada Refit, eliminación de la tarjeta y ajuste del estado/paginación tras 204, además de mensajes de éxito y error sin ocultar la tarjeta ante fallo.

## Fase 4: Validación y cierre

- [X] T008 Ejecutar las pruebas HTTP DELETE focalizadas y registrar su resultado en esta sección.
- [X] T009 Ejecutar las pruebas backend y frontend existentes, y compilar los proyectos backend y frontend afectados; registrar comandos y resultados aquí.
- [X] T010 Validar manualmente confirmar, cancelar, error HTTP/conexión, estado pendiente y actualización del listado; registrar la evidencia aquí.
- [X] T011 Revisar trazabilidad RF/SC-tareas, consistencia OpenAPI y cambios incluidos; cerrar el estado de la iniciativa solo cuando no queden tareas pendientes.

## Dependencias y orden

- T001 precede a toda modificación de aplicación.
- T002 permite ejecutar T003; T004 valida el contrato publicado junto con T002.
- T005 precede a T007; T006 precede a la conexión de interacción en T007.
- T008 y T009 se ejecutan después de los cambios backend/frontend correspondientes; T010 requiere la aplicación ejecutable.
- T011 es la revisión final y depende de las validaciones anteriores.

## Evidencia de validación

- `dotnet test app/backend/tests/RealtorApiTests/RealtorApiTests.csproj --filter 'FullyQualifiedName~DeletePropertyEndpointTests' --no-restore --verbosity minimal`: 6 pruebas aprobadas, 0 fallidas.
- `dotnet test app/backend/tests/RealtorApiTests/RealtorApiTests.csproj --filter 'FullyQualifiedName~OpenApiPublicationTests' --no-restore --verbosity minimal`: 2 pruebas aprobadas, 0 fallidas.
- `dotnet test app/backend/tests/RealtorApiTests/RealtorApiTests.csproj --no-restore --verbosity minimal`: 39 pruebas aprobadas, 0 fallidas.
- `dotnet build app/backend/src/RealtorApi/RealtorApi.csproj --no-restore --verbosity minimal`: compilación correcta con 2 advertencias NU1903 existentes.
- `dotnet build app/frontend/src/RealtorWeb/RealtorWeb.csproj --no-restore --verbosity minimal`: compilación correcta con una advertencia BL0012 existente en el formulario de actualización.
- `dotnet test app/frontend/test/RealtorWeb/RealtorWebTests.csproj --no-restore --verbosity minimal`: 1 prueba aprobada, 0 fallidas.
- Validación manual en navegador con backend SQLite local: cancelar el diálogo conservó la propiedad; confirmar eliminó `Casa Coral Way con jardín tropical`, mostró el mensaje de éxito y redujo el listado de 10 a 9 elementos; detener el backend y confirmar otra eliminación mostró el alert de error y conservó la tarjeta. El estado pendiente quedó cubierto por el botón deshabilitado y el texto `Eliminando...` del componente, además de la compilación del frontend.
- Revisión final: RF-01 a RF-13 y SC-01 a SC-06 tienen tareas asociadas; el contrato publicado contiene `DELETE /api/properties/{id}`; la eliminación de imagen queda fuera de alcance; no se agregaron artefactos distintos de `spec.md`, `plan.md` y `tasks.md`.