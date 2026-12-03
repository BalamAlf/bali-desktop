# Bali Desktop 1.16.1 · conexiones y pruebas

Compilación local de desarrollo sobre 1.16. WPF, Windows x64 y .NET Framework 4.8.1. Los recorridos de prueba usan perfiles aislados y se ejecutan de forma autónoma. Los clics en el ejecutable comprueban la interfaz. Las pruebas de transporte comprueban protocolos y errores sin contar como autenticación real.

## Resultado por conexión

| Conexión | Disponible | Evidencia y límite |
| --- | --- | --- |
| API personalizada | Una configuración de endpoint GET exacto, parámetros fijos en la URL, campos JSON permitidos, cuota y plazo. Bearer opcional protegido con DPAPI. | Lectura pública real de GitHub mediante la tarjeta y el editor flotante. El resultado mostró `full_name` y `default_branch`. |
| API financiera | Configuración separada y skill supervisada para emitir un GET al endpoint autorizado. | Requiere URL real, campos a mostrar y credencial, si procede. Ninguna consulta financiera se ejecutó. |
| GitHub MCP | Catálogo y lectura de un archivo de texto de un repositorio autorizado. Lectura de recursos si el servidor anuncia una URI exacta del mismo repositorio y de un formato admitido. | Transporte simulado, incluido un resultado SSE de `tools/call`. La integración externa requiere un token dedicado. |
| Brave Search | Búsqueda web general por petición explícita, con títulos, enlaces y extractos. Se mantiene Wikipedia para consulta pública sin cuenta. | Brave probado con transporte simulado. Requiere una clave API propia. Wikipedia se verifica mediante consulta pública real. |
| OneDrive remoto | Metadatos y vínculos del directorio de inicio o búsqueda por nombre. Identidad Graph propia y alcance separado. | Construcción de solicitud comprobada. Cuenta no autenticada. La búsqueda remota no abre ni descarga el archivo por sí sola. |
| Outlook y Calendar | OAuth delegado existente, consulta por conversación en el correo y endpoint oficial para intervalos de calendario. | Permisos y formatos comprobados. Autenticación real pendiente. |
| Skills | El flujo existente integra el conector financiero únicamente bajo su propia autorización. | `document-finder` completada desde el editor WPF con documentos locales reales de prueba y confirmación del plan. |

## Uso de una API personalizada

1. Ve a **Ajustes → Conexiones** y elige **API personalizada**. Para el ejemplo público usa el endpoint `https://api.github.com/repos/BalamAlf/bali-desktop`.
2. Da un nombre al servicio, escribe `full_name, default_branch` como campos permitidos y revisa la cuota y el plazo. Para objetos anidados se admite una ruta como `totals.amount`. El proyector también admite listas JSON en la raíz.
3. Deja el token vacío en el ejemplo público. Si el servicio exige Bearer, usa el campo protegido. Las credenciales no forman parte de la URL, del nombre o del esquema. Guarda la autorización de solo lectura.
4. Pulsa **Probar conexión** o escribe «consulta en API leer» desde el chat flotante. El texto de la conversación no puede sustituir la URL ni añadir parámetros.

En **API financiera** se sigue el mismo proceso con un contrato real y sus campos de lectura. Tras autorizarlo, la skill `personal-finance-reader` prepara un plan para «leer». Las consultas parametrizadas por meses, personas o tarjetas necesitan un contrato del proveedor. En esta versión el alcance se limita al endpoint exacto.

El conector rechaza credenciales incrustadas, direcciones privadas, puertos distintos de 443 y redirecciones. Verifica que las direcciones IPv4 resueltas sean públicas y fija la dirección de conexión, manteniendo la verificación TLS del nombre original. Utiliza **curl.exe de Windows** desde el directorio del sistema, sin buscar ejecutables en el PATH. La credencial solo se pasa por entrada estándar y se muestran hasta ocho campos escalares autorizados por perfil. El tamaño de la respuesta se limita a 64 KB. La primera versión admite IPv4 público, GET, Bearer opcional y JSON. OpenAPI, cabeceras de autenticación configurables y catálogos de múltiples operaciones quedan pendientes. [Referencia de curl](https://curl.se/docs/manpage.html)

## MCP y búsqueda web

Con `github-readonly` puedes probar el catálogo. Para autorizar lectura de archivos usa `github-readonly propietario/repositorio` y un token limitado al repositorio, con permisos de lectura. Introduce «consulta en MCP archivo docs/ROADMAP.md». El cliente solo llama a `get_file_contents` si el servidor anuncia un esquema compatible. Rechaza rutas fuera del repositorio y no ejecuta herramientas adicionales. Los protocolos negociados son 2025-11-25 y 2025-06-18. [Herramientas MCP](https://modelcontextprotocol.io/specification/2025-11-25/server/tools) · [Servidor oficial](https://github.com/github/github-mcp-server/blob/main/docs/remote-server.md)

Para buscar en la web con Brave, configura voluntariamente una clave propia en **Búsqueda web · Brave** y revisa primero el saldo y los términos de tu cuenta. Luego escribe «busca en Internet» seguido de un tema público. Bali limita Brave a un máximo de 15 consultas diarias por autorización y espera una petición explícita. Ese control local desconoce otros consumos de la cuenta. Como opción pública sin credenciales, usa «busca en Wikipedia Sistema Solar». Las páginas se abren mediante **Abrir fuente** si el usuario lo elige. [API Brave Web Search](https://api-dashboard.search.brave.com/documentation/services/web-search) · [Planes](https://brave.com/search/api/#plans)

## Microsoft Graph

Sigue el procedimiento del [conector Graph](CONNECTOR_DEVELOPMENT.md#microsoft-outlook-y-calendar) con una aplicación pública Entra propia de Bali Desktop. Para OneDrive remoto agrega el permiso **Files.Read** delegado, elige **OneDrive remoto** y guarda su alcance `onedrive` antes de iniciar sesión en Microsoft. Para correo o calendario utiliza sus tarjetas separadas. La aplicación no concede permisos por el usuario. Una vez autorizado, «busca en OneDrive remoto Proyecto» solicita metadatos y un enlace cuando esté disponible. [Permisos de Microsoft Graph](https://learn.microsoft.com/en-us/graph/permissions-reference)

## Validación de la compilación 1.16.1

La aplicación WPF se probó con un perfil aislado. Desde el chat flotante se envió la consulta con la flecha y se obtuvo el nombre y la rama del repositorio público de Bali. La skill de documentos se inició en el mismo editor y se confirmó mediante el botón de su plan. El Centro de conexiones también verificó la API pública. Las siguientes capturas pertenecen a esa compilación.

- [Consulta a la API en el editor flotante](images/connected-1.16.1/api-teclado-real.png)
- [Skill de documentos en el editor flotante](images/connected-1.16.1/skill-teclado-real.png)
- [Centro de conexiones](images/connected-1.16.1/centro-de-conexiones.png)

Pasaron 334 comprobaciones automatizadas y seis recorridos adicionales. Se verificó mediante conexiones públicas reales la API personalizada, GitHub y Wikipedia. Brave, MCP y Microsoft Graph se validaron con respuestas simuladas o comprobaciones del contrato. No se usaron cuentas privadas, peticiones facturables ni DeepSeek.

En una medición de seis segundos de esta compilación en el equipo de prueba, Bali registró 0,34 % de CPU del equipo y 160 MiB de memoria en reposo. La sesión conectada registró 216 MiB y un turno de GitHub público en WPF tardó 739 ms.
