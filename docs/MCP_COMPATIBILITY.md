# Compatibilidad MCP en Bali Desktop 1.16

El adaptador WPF usa HttpClient de .NET Framework 4.8.1 y un destino fijo de GitHub remote MCP en modo lectura. Envía `initialize`, valida la versión negociada, conserva el identificador de sesión cuando se devuelve y comunica `notifications/initialized`. Se probaron el catálogo y la sesión con transporte simulado. La UI muestra el carácter experimental incluso si el catálogo responde.

El cliente solicita la revisión **2025-11-25** y acepta **2025-06-18** cuando el servidor negocia esa versión. El POST de lectura de catálogo admite JSON y un evento SSE acotado. El catálogo `tools/list` o `resources/list` es informativo. No hay invocación `tools/call`, lectura `resources/read`, OAuth MCP ni ejecución por stdio. Se evaluó la revisión moderna 2026-07-28, que ya no usa el mismo ciclo de sesión. No se anuncia compatibilidad con esa revisión.

Para una prueba real, autoriza el alcance `github-readonly` y una credencial dedicada de lectura del servidor. Configura la tarjeta **MCP de GitHub** y pulsa **Probar conexión**. Si el proveedor exige un flujo de OAuth que Bali no negocia, mantiene el estado pendiente. Los permisos anunciados por el catálogo no son autorizaciones del usuario.

[Transporte 2025-11-25](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports) · [Versiones del protocolo](https://ruby.sdk.modelcontextprotocol.io/protocol-versions/)

[Configuración oficial de GitHub MCP remoto](https://github.com/github/github-mcp-server/blob/main/docs/remote-server.md).
