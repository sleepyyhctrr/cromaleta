# Coordinación local

1. Leer AGENTS.md, STATUS, TASKS y DECISIONS. Consultar memoria local si está disponible. Si una herramienta falla, registrar el motivo y mantener los documentos como fuente de continuidad.
2. El coordinador conserva arquitectura, escritura de archivos, revisión e integración. Encargar piezas autocontenidas y sin datos privados. Evitar llamadas de vuelta entre agentes. No usar Codex Cloud.
3. Reservar un worktree y una rama por escritor. En Windows se admite Worktrunk o el aislamiento del delegado. Para una propuesta de texto de solo lectura no se concede acceso de escritura. Nunca fusionar automáticamente con main.
4. Cada encargo incluye alcance, dependencias, pruebas, exclusiones y un límite de reintentos. La revisión cruzada termina como máximo en dos rondas. Si hay desacuerdo pendiente de decisión se presenta al responsable del repositorio.
5. El integrador revisa el resultado, ejecuta las pruebas y anota resultados y limitaciones. No se piden servicios de pago. La publicación y el envío de contenido privado requieren autorización independiente.

## Registro de esta ejecución

* Codex local y Antigravity estaban autenticados. El catálogo de OpenCode enumeró github-copilot/auto y la segunda solicitud a Copilot produjo una respuesta. GitHub CLI no tenía sesión de publicación. No se necesitó para desarrollar.
* Antigravity realizó el estudio de direcciones. El primer intento de escritura en design/concepts acabó sin cambios por denegación del comando. La segunda petición, de texto y desde la misma copia aislada, entregó los tres SVG. El integrador revisó el marcado, lo visualizó y adaptó los textos. No se fusionó la rama del agente.
* T3 no pudo aprovisionar el worktree de Copilot por un permiso de enlace. El encargo reducido, sin herramientas ni escritura, produjo casos xUnit. El integrador los adaptó a xUnit v3. Tres casos detectaron el recorte de tres bytes cuando el preámbulo de la instancia UTF8 estaba vacío.
* Una ronda independiente de Antigravity revisó Studio.Core. Se reforzaron creación de la ruta del historial, atributos mediante handles y protección de rutas de sistema. Se conserva un ICO si hay conflicto y podría seguir referenciado. Se informa del conflicto y se guarda el registro recuperable. Las pruebas cubren el orden de restauración.
* El servidor Basic Memory no se anunció en esta sesión. El cliente bm falló al cargar FastMCP y uvicorn. Se consultó directamente el almacén Markdown local y se dejó una nota de continuidad sin rutas personales. No se alteró la instalación compartida.

Las verificaciones de laboratorio restantes se describen en [el encargo de compatibilidad](handoffs/COMPATIBILITY.md).
