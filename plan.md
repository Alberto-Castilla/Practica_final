# Plan de implementación: 017-blazor-delete-property

**Rama**: `feat/017-blazor-delete-property` | **Fecha**: 2026-12-11 | **Especificación**: `specs/017-blazor-delete-property/spec.md`

## Resumen

Completar el borrado de propiedades de extremo a extremo. El backend expondrá el contrato público solicitado, validará el UUID, eliminará el registro existente y resolverá como `404` las solicitudes repetidas o la carrera entre borrados. El listado de Blazor ofrecerá una acción con confirmación, invocará el cliente Refit y actualizará el estado visible con resultado o error.

## Decisiones técnicas

- **Persistencia**: eliminación física mediante EF Core. No se requiere migración ni se conserva una marca de borrado; las consultas vigentes dejan de encontrar el registro al confirmar la transacción.
- **Concurrencia**: buscar el registro y eliminarlo; convertir tanto el registro inexistente como `DbUpdateConcurrencyException` durante el borrado en el resultado 404. No capturar errores de cancelación ni errores ajenos a la carrera como si fueran 404.
- **Imagen**: no borrar el archivo señalado por `ImageUrl`. Esta iniciativa no define la titularidad ni retención del recurso; la eliminación del registro y la imagen no deben convertirse en una operación parcialmente acoplada.
- **Confirmación**: usar el diálogo nativo de confirmación del navegador desde la lista. Su respuesta negativa termina el flujo antes de la llamada HTTP.
- **Ubicación**: acción solo en `PropertyCard` del listado; después del 204, actualizar inmediatamente la página actual para quitar la propiedad y corregir sus contadores/paginación.
- **API cliente**: añadir la operación DELETE a `IPropertiesApi` mediante Refit. Una respuesta 204 se representa sin contenido de retorno; los errores HTTP se manejan como `ApiException` y la pérdida de conexión como error general.
- **Estado de solicitud**: deshabilitar la acción de la propiedad mientras su petición está activa. En éxito, retirar esa tarjeta; en fallo, preservar la respuesta y mostrar el mensaje de error.
- **OpenAPI**: mantener el documento publicado alineado con el endpoint y validar su coherencia mediante las pruebas existentes.

## Arquitectura y áreas de cambio

- Backend: nuevo slice vertical bajo `Features/Properties/DeleteProperty`, con validador/consulta por UUID, handler de persistencia y mapeo de resultados HTTP.
- API pública: `DELETE /api/properties/{id}`, acceso anónimo coherente con los endpoints existentes, respuesta 204 sin cuerpo, 400 de validación y 404 por inexistencia.
- Frontend: ampliar `IPropertiesApi`; pasar la acción de eliminación desde la tarjeta al listado, que controla confirmación, llamada, estados, mensajes y actualización de página.
- Contrato publicado: reflejar la operación DELETE en el OpenAPI versionado si el mecanismo existente lo requiere.
- Pruebas: prueba HTTP con SQLite para observar contrato, persistencia, aislamiento, errores y concurrencia. Se justifica esta prueba de integración en vez de una prueba unitaria aislada porque los requisitos dependen del status HTTP, cuerpo 204, pipeline de validación y persistencia real.
- UI: compilación del proyecto Blazor y comprobación manual de confirmación, cancelar, éxito y error. El proyecto no dispone actualmente de un marco de pruebas de componentes Blazor; no se añadirá una dependencia de pruebas como parte de esta iniciativa.

## Secuencia de implementación

1. Activar `017-blazor-delete-property` como feature vigente y cerrar los tres artefactos de especificación, plan y tareas antes de tocar código de aplicación.
2. Implementar y validar el slice backend con pruebas de contrato HTTP centradas en DELETE, sin afectar a propiedades no seleccionadas.
3. Añadir la llamada Refit y el flujo de eliminación en el listado, con protección frente a doble envío y feedback comprensible.
4. Actualizar el contrato OpenAPI publicado cuando corresponda y ejecutar pruebas backend y compilación frontend.
5. Registrar la evidencia de validación y marcar tareas completadas en `tasks.md`; no añadir artefactos adicionales a la carpeta de la iniciativa.

## Estrategia de verificación

- Probar identificador inválido (`400`), inexistente (`404`), existente (`204` sin cuerpo), segunda eliminación (`404`), detalle posterior (`404`) y listado posterior sin el registro eliminado.
- Comprobar que una propiedad no objetivo conserva sus datos.
- Ejecutar dos solicitudes concurrentes para el mismo identificador y comprobar que como máximo una responde `204` y las demás responden `404`.
- Ejecutar las pruebas backend focalizadas y el conjunto backend si el coste es razonable; ejecutar `dotnet build` y las pruebas frontend existentes.
- Validar manualmente que cancelar no llama a la API, que no se permiten envíos repetidos, que el éxito quita la tarjeta y que los errores conservan la tarjeta.
- Verificar la publicación y consistencia del OpenAPI con las herramientas de pruebas disponibles.

## Alcance y estructura

La iniciativa comprende backend y frontend dentro de la solución Realtor existente. No añade tablas, migraciones, componentes de detalle, borrado de imágenes ni infraestructura de autenticación. La carpeta de la iniciativa contendrá exactamente `spec.md`, `plan.md` y `tasks.md`, según la gobernanza del repositorio.

## Revisión de constitución

- **Solución compartida y arquitectura canónica**: PASS; se extiende el slice backend y la aplicación Blazor existentes.
- **Spec-Driven Development**: PASS; este plan deriva de `spec.md` y precede a `tasks.md` e implementación.
- **Stack obligatorio y contratos**: PASS; Minimal API, EF Core, Refit y Blazor.
- **Pruebas permitidas**: PASS con excepción justificada; pruebas HTTP SQLite limitadas al contrato y persistencia que no puede observarse mediante pruebas unitarias del handler.
- **Idioma, alcance y verificabilidad**: PASS; artefactos en español, requisitos observables y sin soporte de borrado de imágenes.