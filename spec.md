# Especificación: Eliminación de propiedades desde el catálogo

**Rama de funcionalidad**: `017-blazor-delete-property`

**Estado**: Implementada

**Entrada**: El catálogo permite listar, consultar, registrar y actualizar propiedades. Esta iniciativa completa el ciclo de gestión al permitir retirar una propiedad existente.

## Ciclo de estado

- Estado inicial: **Borrador**
- Transiciones permitidas: **Borrador -> Aprobada -> En implementacion -> Implementada**
- No cerrar como **Implementada** hasta completar las tareas y registrar evidencia de validación en `tasks.md`.

## Objetivo

Como operador del catálogo Realtor, quiero eliminar una propiedad existente por su identificador, para retirarla de las consultas normales del catálogo.

## Alcance

- Eliminar una propiedad mediante el contrato público `DELETE /api/properties/{id}`.
- Ofrecer la acción Eliminar desde cada tarjeta del listado de propiedades.
- Solicitar confirmación explícita antes de enviar la operación.
- Mostrar confirmación después de una eliminación exitosa y retirar la propiedad de la vista actual.
- Informar fallos de forma comprensible y mantener visible la propiedad cuando la operación no se complete.
- Mantener disponibles, sin cambios, las demás propiedades.

La operación es idempotente únicamente en sus efectos: la primera eliminación existente puede tener éxito; las solicitudes posteriores para ese identificador informan que la propiedad ya no existe.

## Decisiones funcionales

- La eliminación solo afecta al registro de la propiedad. El recurso señalado por `imageUrl` no se elimina como parte de esta iniciativa y queda fuera de alcance.
- La acción se ofrece desde el listado; no se añade a la página de detalle.
- Cancelar la confirmación no envía ninguna solicitud.

## Actores y dependencias

- **Operador del catálogo**: inicia o cancela la eliminación y recibe el resultado.
- **Catálogo Realtor**: valida el identificador, elimina la propiedad y mantiene las consultas coherentes.
- La iniciativa depende de las operaciones vigentes de listado y consulta de detalle y de la interfaz actual de tarjetas.

## Historias de usuario y escenarios de aceptación

### HU-1 — Eliminar una propiedad desde el listado (Prioridad: P1)

Como operador del catálogo, quiero retirar una propiedad desde su tarjeta para mantener el catálogo actualizado.

**Escenario 1 — Eliminación exitosa**

Dado que existe una propiedad con identificador válido, cuando se confirma su eliminación, entonces el endpoint responde `204 No Content` sin cuerpo, y la propiedad deja de aparecer en el listado y de estar disponible en la consulta de detalle.

**Escenario 2 — Cancelar la eliminación**

Dado que se solicita confirmación, cuando el operador cancela, entonces no se envía la solicitud y la propiedad permanece disponible.

**Escenario 3 — Propiedad inexistente o eliminada previamente**

Dado que no existe una propiedad con el identificador solicitado, cuando se intenta eliminarla, entonces la respuesta es `404 Not Found` y ninguna otra propiedad cambia.

**Escenario 4 — Identificador inválido**

Dado que el identificador no tiene el formato UUID admitido por el catálogo, cuando se intenta eliminar la propiedad, entonces la respuesta es `400 Bad Request` y no se modifica el catálogo.

**Escenario 5 — Propiedades concurrentes**

Dado que se envían dos eliminaciones concurrentes para la misma propiedad existente, cuando ambas terminan, entonces como máximo una responde con éxito y la otra informa `404 Not Found`; ninguna otra propiedad se modifica.

**Escenario 6 — Catálogo con otras propiedades**

Dado que existen varias propiedades, cuando se elimina una, entonces las demás permanecen disponibles y sin cambios.

### HU-2 — Recibir un resultado claro en la interfaz (Prioridad: P1)

Como operador, quiero saber si el borrado se completó para no seguir interactuando con una propiedad retirada ni asumir un resultado incierto.

**Escenario 1 — Actualización visible**

Dado que la eliminación termina correctamente, cuando la interfaz recibe la respuesta exitosa, entonces quita la tarjeta de la vista actual, muestra una confirmación y bloquea solicitudes duplicadas mientras la operación está en curso.

**Escenario 2 — Error del servidor o conexión**

Dado que la eliminación fue confirmada, cuando ocurre un error HTTP o se pierde la conexión, entonces la tarjeta permanece visible, se muestra un mensaje comprensible y no se informa éxito.

**Escenario 3 — Imagen asociada**

Dado que la propiedad tiene un valor en `imageUrl`, cuando se elimina el registro, entonces el recurso de imagen no es eliminado por esta iniciativa.

## Requisitos funcionales

- **RF-01**: El sistema DEBE permitir solicitar la eliminación de una propiedad por su identificador usando el contrato `DELETE /api/properties/{id}`.
- **RF-02**: Si la propiedad existe y se elimina, el sistema DEBE responder `204 No Content` y no incluir contenido en el cuerpo.
- **RF-03**: Si la propiedad no existe o ya fue eliminada, el sistema DEBE responder `404 Not Found` sin modificar otras propiedades.
- **RF-04**: Si el identificador no tiene el formato UUID admitido, el sistema DEBE responder `400 Bad Request` sin modificar el catálogo.
- **RF-05**: Tras la eliminación, la propiedad NO DEBE aparecer en el listado ni en la consulta de detalle; la consulta de detalle debe responder `404 Not Found`.
- **RF-06**: El borrado de una propiedad NO DEBE alterar las demás propiedades del catálogo.
- **RF-07**: La operación DEBE ser pública y no requerir autenticación.
- **RF-08**: El listado DEBE ofrecer una acción Eliminar para cada propiedad y solicitar confirmación explícita antes de invocar la operación.
- **RF-09**: Si se cancela la confirmación, el sistema NO DEBE enviar la solicitud de eliminación.
- **RF-10**: Tras un `204`, la interfaz DEBE quitar la propiedad de la vista actual y mostrar confirmación.
- **RF-11**: Ante error HTTP o de conexión, la interfaz DEBE mantener la propiedad visible y mostrar un mensaje comprensible.
- **RF-12**: La interfaz NO DEBE enviar solicitudes duplicadas para la misma propiedad mientras una eliminación está en curso.
- **RF-13**: La eliminación del registro NO DEBE eliminar el recurso referido por `imageUrl`.

## Casos límite

- Dos solicitudes concurrentes para el mismo identificador: como máximo una eliminación exitosa; la otra obtiene 404.
- Una segunda solicitud después de una eliminación completada obtiene 404.
- La propiedad puede tener o no una imagen asociada; el recurso de imagen permanece fuera del proceso de borrado.
- Si la conexión se interrumpe después de que el servidor haya aplicado la eliminación, la interfaz informa el resultado incierto como error y no finge éxito; una consulta posterior determina el estado real.
- Mientras hay una solicitud en curso, la acción correspondiente queda deshabilitada para impedir reenvíos.
- El detalle solicitado después del borrado responde 404.

## Fuera de alcance

- Eliminación lógica, recuperación o papelera de reciclaje.
- Eliminación de archivos locales o recursos externos apuntados por `imageUrl`.
- Acción de eliminación desde la página de detalle.
- Borrado masivo, autenticación, auditoría o control de concurrencia optimista.

## Criterios de éxito

- **SC-01**: Una propiedad existente eliminada responde 204 sin cuerpo y no aparece en consultas posteriores.
- **SC-02**: Identificadores inválidos responden 400; identificadores inexistentes o ya eliminados responden 404.
- **SC-03**: Eliminar una propiedad no cambia ninguna otra propiedad.
- **SC-04**: Cancelar no genera una solicitud de borrado; confirmar elimina la tarjeta y presenta una confirmación.
- **SC-05**: Ante error HTTP o de conexión, la tarjeta permanece disponible y la interfaz comunica el fallo.
- **SC-06**: Las solicitudes repetidas o concurrentes no eliminan otras propiedades y, como máximo, una solicitud para el mismo registro informa éxito.

## Suposiciones

- El identificador admitido conserva el formato UUID canónico usado por la consulta de detalle.
- El cliente API responde correctamente a una respuesta exitosa sin cuerpo.
- La propiedad y la imagen no tienen una política de retención externa que obligue a eliminar el archivo junto al registro.