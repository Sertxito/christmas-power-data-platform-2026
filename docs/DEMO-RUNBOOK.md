# Guion de las demos

Sesión de 30 minutos en total, incluidas las diapositivas. Ambas demos requieren los recursos Azure y el catálogo cargado. El catálogo tiene 30 fichas de ejemplo marcadas como `reviewed`. Esa marca confirma la aprobación de la fuente, no una revisión pedagógica ni de seguridad: materiales, cantidades e instrucciones no están revisados. Por eso la demo debe presentarse como técnica, y el aviso «no realizar en casa ni sin supervisión» debe quedar visible en cada actividad generada.

## Antes de la sesión

- [ ] Recursos Azure desplegados con `infra/bicep/main.bicep` en tu suscripción (ver README, sección «Aprovisionamiento de Azure») y RBAC vigente.
- [ ] Catálogo cargado con `./scripts/load-catalog.ps1` (30 documentos).
- [ ] Aspire Dashboard: `./scripts/start-dashboard.ps1` (Docker o Podman). Comprobar que `http://localhost:18888` abre.
- [ ] `./scripts/start-api.ps1` y `./scripts/start-frontend.ps1`.
- [ ] `./scripts/preflight.ps1` sin ERROR. Revisar los WARN.
- [ ] Ensayo completo de las dos demos (abajo) con las respuestas esperadas.

## Resultados de referencia (ensayo del 2026-12-09)

Tu ejecución puede variar en tiempos e identificadores; lo que debe cumplirse es la forma de la respuesta y los spans.

- Volcanes 8 años, 45 min: `exp-volcanes-001`, validación `ok`, 14 s aprox. Planificación suma 45 min.
- Adaptación a 14 años con `keepExperiment: true`: mismo experimento, validación `ok`.
- Electricidad estática 10 años, 30 min: `exp-electricidad-estatica-001`, validación `ok`, 8,5 s aprox.
- Latencia inducida (`DemoFaults__SearchDelayMs=3000`): en Aspire, `tool.search_experiments` 7,57 s, `search.experiments.hybrid` 4,55 s. La diferencia (≈3 s) es el retraso inducido. La duración total de la petición sube a unos 24 s porque el modelo hace varias llamadas.
- Error inducido (`DemoFaults__FailGetExperimentDetails=true`): respuesta 502 con `code: EXPERIMENT_DETAILS_UNAVAILABLE` y `traceId`. En Aspire, el span raíz y `activity.generate` aparecen con error.


## Qué preparar

- Navegador con la app en `http://localhost:4200` y el dashboard en `http://localhost:18888` en pestañas separadas.
- Terminal con `DemoFaults__*` **sin definir** (valores por defecto) para la demo 1.
- Capturas de ejecuciones anteriores en `docs/capturas/` (ensayo de 2026-12-09). Son capturas, no ejecuciones en vivo: al enseñarlas, decirlo.

## Demo 1: generar y adaptar (≈ 12 min)

**Qué enseñar:** el agente busca en el catálogo, elige un experimento revisado y la aplicación valida la planificación; luego se adapta a otra edad sin cambiar el experimento.

**Petición A (valores del formulario):** Tema `volcanes` · Edad `8` · Participantes `20` · Duración `45` · Restricciones `Incluir materiales, instrucciones, seguridad y planificación por tiempos.`
(Lo que se cuenta en voz alta: «prepara un taller de volcanes para 20 niños de 8 años, 45 minutos, con materiales, instrucciones, seguridad y planificación».)

**Resultado esperado:** `experimentId = exp-volcanes-001`, materiales de la ficha (bicarbonato, vinagre, detergente, colorante opcional, recipiente, gafas), planificación cuya suma es exactamente 45 min, seguridad y fuente de la ficha, `validation.status` `ok` o `warning` (la duración de la actividad completa puede diferir del experimento aislado de 45 min), `humanReviewRequired = true`, `traceId` no vacío.

**Petición B (adaptación, sobre la actividad de A):** Edad objetivo `14` · Duración vacía (mantiene 45) · Profundidad científica `Intermedia` o `Avanzada` · Mantener experimento marcado.
(Lo que se cuenta: «misma actividad para 14 años, mismo experimento, más profundidad y preguntas».)

**Resultado esperado:** mismo `experimentId`, mismos materiales e instrucciones, seguridad conservada, explicación y preguntas nuevas, fuentes preservadas. Si la adaptación no encaja, la respuesta lo explica con un error de validación en vez de cambiar de experimento.

**Qué contar:** la propuesta del modelo es la parte agéntica; la suma de minutos, la edad, la revisión y las fuentes las comprueba el código. El modelo no redacta materiales ni fuentes.

**Plan B:** si Azure no responde, mostrar la captura de la ejecución anterior y explicar que es una captura. No presentarla como ejecución en vivo.

## Demo 2: trazabilidad, latencia y error (≈ 12 min)

**Qué enseñar:** cómo una respuesta lleva a su traza en Aspire Dashboard y cómo se ven la latencia y un error inducido.

**Petición (valores del formulario):** Tema `electricidad estática` · Edad `10` · Participantes `20` · Duración `30` · Restricciones `Usar únicamente experimentos disponibles en el catálogo.`

**Recorrido:** ejecutar → mostrar resultado → copiar `traceId` → abrir Aspire (`http://localhost:18888`) → localizar la traza → inspeccionar spans → identificar la petición HTTP, `agent.propose`, el modelo, `tool.search_experiments`, `search.experiments.hybrid`, la validación y `embeddings.create` → comparar duraciones.

**Latencia controlada:** definir `DemoFaults__SearchDelayMs=3000` y reiniciar la API. El span `tool.search_experiments` refleja los 3 s añadidos y el atributo `demo.induced_delay_ms`. Etiquetar el retraso como inducido al enseñarlo.

**Error controlado:** definir `DemoFaults__FailGetExperimentDetails=true` y reiniciar la API. La herramienta `get_experiment_details` falla; el span queda en error con el evento `exception`, el atributo `demo.induced_failure`, y la respuesta es un 502 controlado con `traceId`. Etiquetar el fallo como inducido. Desactivar la variable al terminar.

**Qué contar:** Aspire Dashboard es una herramienta de diagnóstico local, no monitorización de producción. Los controles de demo solo existen en Development.

**Plan B:** capturas de la traza de un ensayo anterior, identificadas como capturas, con su `traceId` si se conservó.

## Tiempos

Sesión total de 30 minutos, incluidas las diapositivas.

| Bloque | Minutos |
|---|---|
| Introducción y diapositivas 1–7 | 7 |
| Demo 1 | 8 |
| Diapositivas 9–11 | 3 |
| Demo 2 | 8 |
| Diapositivas 14–16 y preguntas | 4 |
