# Conectores de Bali Desktop

`IConnectorProvider` registra identificador, autenticación, destinos y operaciones por implementación. `InitConnections` coloca el proveedor en el registro de Conexiones y registra su permiso en el router. `ReadConnector` valida concesión y generación, cuota, exclusión mutua y plazo. Pasa una copia de la concesión al proveedor. Tras la respuesta vuelve a comprobar que el alcance siga autorizado. Los proveedores devuelven un `ConnectorReply` con texto, fuente y una referencia opcional que la aplicación vuelve a validar al abrirla. El proveedor devuelve datos y jamás define acciones del asistente.

## Outlook y Calendar

1. En **Microsoft Entra admin center → App registrations → New registration**, crea una aplicación separada identificada como Bali Desktop. Elige el tipo de cuenta que debe utilizarse. Anota **Application (client) ID** y **Directory (tenant) ID**.
2. Ve a **Authentication → Advanced settings → Allow public client flows** y habilítalo si la política de la organización permite Device Code. Este flujo no requiere contraseña dentro de Bali ni secreto de cliente.
3. En **API permissions → Add a permission → Microsoft Graph → Delegated permissions**, agrega **Calendars.ReadBasic** para calendario y **Mail.Read** si vas a leer correo y sus fragmentos. Quita permisos ajenos a esta finalidad. Si Entra exige consentimiento de administrador, pídelo al administrador de tu tenant.
4. En Bali abre **Calendario Microsoft** con alcance `calendario`, o **Correo Outlook** con alcance `correo`. Guarda la autorización del servicio. En la configuración introduce el ID de cliente y el tenant por separado. Se acepta el GUID del tenant o `common`, `organizations` y `consumers` según el tipo de registro.
5. Pulsa **Iniciar sesión en Microsoft**. Abre el navegador del sistema desde el aviso y copia el código mostrado a la pantalla de Microsoft. Confirma el permiso solicitado. Luego pulsa **Probar conexión**. «Conectado» se muestra solo si la lectura fue correcta.
6. Para agregar datos al resumen o al agente activa **Incluir en respuestas de agenda o resumen** y guarda la autorización. En el chat puedes probar «consulta en calendario mañana», «consulta en calendario intervalo 2026-12-03 2026-12-08», «consulta en Outlook no leídos», «consulta en Outlook asunto confirmación» o «consulta en Outlook remitente agente@ejemplo.com». El intervalo termina al inicio del último día en hora local. Los horarios de respuesta se indican en UTC.
7. El acceso caduca con el token y se renueva con el botón de inicio de sesión. Esta edición no conserva un token de refresco. **Desconectar** revoca el permiso local y retira el token cifrado. El consentimiento del proveedor se gestiona desde la cuenta Microsoft o Entra.

Si el flujo público está bloqueado por acceso condicional, mantén el servicio desconectado. La alternativa futura es navegador del sistema con PKCE y redirección loopback. Guías oficiales de [Device Code](https://learn.microsoft.com/en-us/entra/identity-platform/v2-oauth2-device-code) y [permisos delegados](https://learn.microsoft.com/en-us/graph/permissions-reference).

## Extensiones de lectura

GitHub utiliza operaciones fijas. Para un archivo escribe `archivo docs/ROADMAP.md` en el repositorio autorizado. Para privados, crea un token de granularidad fina limitado al repositorio con los permisos de lectura necesarios, normalmente **Contents**, **Issues** y **Pull requests** según la operación. No uses el token de publicación de este proyecto.

La API REST existente acepta un solo endpoint exacto de api.github.com sin parámetros configurables ni redirecciones. Un proveedor financiero deberá declarar un contrato de lectura, límites y autenticación, y asegurar resolución de destino y conexiones antes de aceptar dominios arbitrarios. No se necesita registrar compras para añadir una lectura.

La búsqueda en Internet usa [MediaWiki Action API](https://www.mediawiki.org/wiki/API:Search) como fuente pública acotada. Un proveedor web general puede añadirse detrás de la misma interfaz cuando haya una cuenta API y límites autorizados. Las suscripciones de otros productos no conceden acceso API por sí solas.

[Calendario por intervalo](https://learn.microsoft.com/en-us/graph/api/calendar-list-calendarview) · [Límites REST de GitHub](https://docs.github.com/en/rest/using-the-rest-api/rate-limits-for-the-rest-api)
