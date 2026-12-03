# Bali Skills · formato declarativo 1

Bali admite directorios locales y ZIP de hasta 64 KB, con `bali-skill.json` obligatorio en la raíz y `SKILL.md` opcional como documentación. El formato de [Agent Skills](https://agentskills.io/specification) inspira el archivo explicativo. Bali ejecuta solo el manifiesto propio con acciones enumeradas. El Markdown, posibles instrucciones de red y dependencias permanecen fuera de la ejecución.

```json
{
  "id": "document-finder",
  "name": "Buscar documentos",
  "version": "1.0.0",
  "author": "Bali Desktop",
  "description": "Busca referencias en carpetas autorizadas.",
  "steps": ["documentos"]
}
```

El ID es minúsculo y admite letras, números y guion. La versión tiene tres números. La lista debe tener entre uno y seis pasos distintos. Acciones disponibles: `agenda`, `pendientes`, `memoria` (proyecto activo), `obsidian`, `documentos`, `github-commits`, `github-releases`, `github-incidencias`, `calendario`, `correo`, `cpu`, `ram`, `disco` y `finanzas` (reservada, bloqueada hasta disponer de conexión). Los pasos no pueden declarar URL, comandos ni permisos adicionales. Los parámetros para documentos se indican desde el chat.

Abre **Conexiones → Skills declarativas**. Importa y revisa los pasos, instala y activa el paquete. Una actualización aparece desactivada hasta volver a revisarla. Las generaciones de instalación evitan que un plan anterior sobreviva a un cambio de skill. Desactiva o desinstala desde la misma sección. El perfil guarda exclusivamente el manifiesto validado, sin copiar archivos arbitrarios.

Ejemplos instalables en [skills/examples](../skills/examples). El plan requiere el nivel Asistido de Automatizaciones y confirmación por turno. Una skill no concede permisos a los conectores. Cuando faltan permisos se prepara un plan con los pasos disponibles y se muestran los pasos antes de confirmar. Los permisos se revisan nuevamente antes de cada lectura.
