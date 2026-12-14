# Búsqueda (Azure AI Search)

## Índice `science-experiments-v1`

- Clave: `id`.
- Campos buscables (analizador `es.lucene`): `title`, `description`, `retrievalText`.
- Campos filtrables: `category`, `minimumAge`, `maximumAge`, `reviewStatus`. `estimatedDurationMinutes` solo se devuelve, no se filtra.
- Campo vectorial `contentVector`: 1536 dimensiones, HNSW, similitud coseno, perfil `science-hnsw-cosine`.
- `payload`: ficha completa en JSON, recuperable, no buscable. Se usa para `get_experiment_details`.
- Semantic ranker: **desactivado**.

## Embeddings

- Modelo `text-embedding-3-small` con `dimensions = 1536`, generado desde la aplicación .NET (`AzureOpenAiEmbeddingService`), no con vectorización integrada.
- Durante la carga: un embedding por ficha, sobre `retrievalText` (título, descripción, categoría, conceptos, materiales, objetivos y explicación).
- Durante la consulta: un embedding de `tema + restricciones`. No se vectoriza dos veces el mismo texto en una misma operación.

## Carga idempotente

`./scripts/load-catalog.ps1` ejecuta `dotnet run -- --load-catalog`:

1. Lee `data/experiments/*.json` y valida `reviewStatus` (`pending`, `reviewed`, `rejected`).
2. Comprueba el índice. Si no existe, lo crea. Si existe con otra dimensión en `contentVector`, **se detiene** con un error que exige migración controlada: crear un índice nuevo y recargar. No se borra ningún índice.
3. Sube los documentos con `MergeOrUpload`: actualizar sin duplicar.

## Búsqueda

- Búsqueda **híbrida**: texto (`tema + restricciones`) y vector `contentVector` con `KNearestNeighborsCount = top`.
- `top = 5`.
- Filtro obligatorio: `reviewStatus eq 'reviewed' and minimumAge le {edad} and maximumAge ge {edad}`.
- La duración no se filtra; se devuelve con advertencia si difiere.
- Recuperación por ID: `GetDocument(id)`; `payload` se deserializa a la ficha completa.

## Identidad

Lectura en runtime con Search Index Data Reader. Carga y administración con Search Index Data Contributor y el rol de administración, solo en la fase de setup.
