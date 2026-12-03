# Bali Desktop 1.16 · Connected Intelligence

Compilación de desarrollo para Windows x64, WPF y .NET Framework 4.8.1. Base pública 1.15 RC1 `a0bd82a`. El desarrollo vive en `development/1.16-connected-intelligence`.

## Uso

1. Abre **Ajustes → Conexiones → Servicios conectados**. Selecciona una tarjeta. Revisa el destino, el límite diario y el tiempo de espera. Guarda la autorización de solo lectura durante 30 días.
2. Usa **Probar conexión** para leer el servicio. El estado «Conectado» exige una lectura correcta del servicio. Una configuración guardada se muestra como pendiente.
3. Para GitHub público deja el token vacío, usa `BalamAlf/bali-desktop` y escribe «¿Cuál es la última versión de Bali Desktop?» o «consulta en GitHub ramas». La búsqueda rápida muestra la publicación más reciente, incluidas candidatas.
4. Para datos locales elige una carpeta específica o varias carpetas disjuntas. Usa `|` para separar carpetas y rutas relativas exactas que quieras excluir. Ejemplos: «busca en Obsidian Atlas», «busca en documentos horizonte ext:txt», «busca en OneDrive factura desde:2026-10-01». Las coincidencias incluyen ruta, sección o página, fecha y fragmento cuando se pudo leer.
5. «Busca en Wikipedia Sistema Solar» envía únicamente ese término al sitio público. Se muestran referencias enciclopédicas, con enlace.
6. Desde **Skills declarativas**, instala un ejemplo o importa un manifiesto. Actívalo. Por ejemplo, «usa skill document-finder Horizonte». Confirma el plan con los pasos indicados.
7. Para una rutina GitHub, escribe «prepara una revisión de releases», confirma, comprueba el resultado y guarda la secuencia en Automatizaciones. En el nivel adecuado puedes autorizar la rutina y crear un horario de 60 minutos o más. Está desactivada hasta que se configure y apruebe. La aplicación debe estar en ejecución. Si cambia el permiso del repositorio, vuelve a preparar el plan.

Para conservar una referencia, di «guarda la última fuente» dentro de la misma conversación. La aplicación guarda procedencia durante siete días cuando la memoria lo permite. La lectura original permanece local en la sesión. En voz, una transcripción dudosa pide repetir o escribir antes de enviar un término a un servicio externo.

## Matriz de capacidades

| Servicio u operación | Implementación y autenticación | Tipo de prueba | Resultado y límites |
| --- | --- | --- | --- |
| GitHub público | GET fijado a HTTPS, repositorio autorizado, token opcional | Externa real | Repositorio, ramas, commits, releases, tags, incidencias, PR, README y archivo en BalamAlf/bali-desktop. Última versión desde el chat flotante. Primera página y tamaño acotado. |
| GitHub privado | Token de lectura por DPAPI CurrentUser | Simulada | Proyección de campos y redirección bloqueada. Cuenta privada sin verificar. |
| Obsidian | Carpetas autorizadas, lectura local incremental en RAM | Local real | Bóveda sintética, Markdown, búsqueda de texto, secciones, etiquetas y enlaces como texto. Exclusión de carpeta verificada. Sin grafo de backlinks ni metadatos YAML completos. |
| OneDrive sincronizado y documentos | Carpetas fijas, formatos PDF, DOCX, TXT, Markdown y CSV. Sin cuenta en el cliente | Local real y pruebas existentes de lectores | TXT y filtros en escenario real. PDF y DOCX reutilizan lectores existentes. Archivos de nube o de reanálisis se omiten sin hidratarlos. OneDrive remoto sin implementar. |
| Outlook y calendario | Device Code delegado, aplicación Entra independiente | Validación de URL y permisos en pruebas | Consentimiento real pendiente. Filtros, eventos por intervalo UTC y detección de solapamientos recibidos. Sin envío, edición, estimación de horas libres ni borradores desde el conector. |
| REST de lectura | URL exacta HTTPS en lista de destinos, token opcional | Simulada | Se mantiene el conjunto de rutas de api.github.com. Registro genérico de hosts, importación OpenAPI y conexión financiera requieren una extensión revisada. |
| Wikipedia en español | GET público con usuario agente identificado y autorización local | Externa real | Consulta con títulos, fragmentos y enlaces. Búsqueda limitada a Wikipedia. |
| GitHub MCP | Streamable HTTP, servidor fijo y token independiente | Simulada | Negociación de versiones y catálogo. Recursos como catálogo si el servidor los anuncia. La cuenta del usuario queda pendiente. |
| Bali Skills | Manifiesto declarativo y autorización por cada herramienta | Local real y simulación de controles | Instalación por carpeta y ZIP, rechazo de ruta inválida, skill de documentos ejecutada en WPF. |
| Agente y automatización | Planes ya existentes con permisos vigentes y alcance de conector | WPF y pruebas existentes | Resumen y proyecto reutilizan planes. Las pruebas reales del agente validan el recorrido local; Graph sigue pendiente. El horario conectado se limita a releases GitHub con aprobación explícita. |
| Memoria, revocación y cancelación | Cambio de generación en registro local; memorias con procedencia | Local real y proveedor de espera simulado | Revocación bloqueada tras reiniciar, registro de skill persistente, solicitud cancelada libera el proveedor. |
| DeepSeek, voz y Bali Life | Subsistemas existentes | Pruebas de regresión | El recorrido conectado no utilizó el proveedor facturable. |

Antes de este desarrollo ya existían lecturas locales, integración simulada de GitHub y MCP, DPAPI y permisos persistentes, agente con confirmación y editor flotante. Las automatizaciones no aceptaban conectores programados. Graph admitía lecturas limitadas con token delegado externo, con autenticación real pendiente. OneDrive se limitaba al disco.
El índice inspecciona hasta 500 entradas y lee hasta 60 documentos pequeños por consulta; detecta cambios por fecha y tamaño. Los resultados que exceden los límites indican que la búsqueda fue acotada. Se recomienda dividir carpetas grandes en alcances por proyecto.

## Autorizaciones pendientes y distribución

Sigue [Configuración de conectores](CONNECTOR_DEVELOPMENT.md) para registrar Outlook y Calendar. Para la API financiera será necesario proporcionar el contrato del servicio, el origen HTTPS, los endpoints GET, el método de autenticación, los límites y permiso explícito para su lectura. Para GitHub MCP habrá que autorizar una credencial de lectura separada.
La futura documentación pública puede usar las capturas de esta rama: inicio de Conexiones, catálogo de skills, GitHub con fuente y ejecución local. El manual de 1.15 se conserva como referencia de funciones aprobadas. Esta rama no modifica los paquetes publicados.

[Desarrollo de conectores](CONNECTOR_DEVELOPMENT.md) · [Seguridad](CONNECTOR_SECURITY.md) · [Bali Skills](BALI_SKILLS_SPECIFICATION.md) · [MCP](MCP_COMPATIBILITY.md)

## Verificación de la compilación de desarrollo

- 327 comprobaciones en la suite general. En WPF pasaron 21 comprobaciones conectadas, la restauración en un segundo proceso, 27 de conversación flotante, 13 del agente personal y 9 de experiencia. En la habitación se comprobaron ajuste de ventana, silueta con ratón, foco de teclado y pose de descanso.
- Llegar a la mascota visible desde el lanzamiento con el perfil habitual tardó 1,15 s. En el perfil sintético, una muestra de reposo de 6 s tras el arranque registró 0,80 % de CPU del equipo y 157 MiB residentes. La primera búsqueda en la bóveda de prueba tardó 176 ms. El turno real de GitHub tardó 1,05 s. La sesión conectada llegó a 235 MiB residentes en el punto de captura. Son muestras de un portátil y no cuantifican bóvedas grandes.
- En Bali Life, el diorama en reposo registró 210 MiB y 2,86 % de CPU del equipo durante una muestra de 5 s próxima a la apertura. El tramo de desplazamiento y descanso registró 230 MiB y 1,26 % en 5 s. No se hizo una comparación pareada con la 1.15.
- Los resultados externos corresponden a servicios públicos sin autenticar. Las pruebas de OAuth y MCP no representan una conexión de cuenta real. Se usaron cero solicitudes a DeepSeek.

[Centro de conexiones](images/connected-1.16/centro-de-conexiones.png) · [Skills](images/connected-1.16/centro-skills.png) · [Turno real de GitHub](images/connected-1.16/github-conversacion.png) · [Skill local ejecutada](images/connected-1.16/skill-conversacion.png)
