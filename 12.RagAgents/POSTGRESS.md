# Optional exercises: move Robby's retrieval to PostgreSQL

The Chapter 12 samples stay in memory. For these exercises, work in copies of the keyword and vector samples. Keep the agents, questions, and citation instructions; replace only the retrieval backend.

## Shared setup: start PostgreSQL

From `12.RagAgents`, run the following in PowerShell with Docker running in Linux-container mode. The pgvector image also supports ordinary PostgreSQL full-text search, so one container serves both exercises.

```powershell
$container = 'robby-rag-' + [guid]::NewGuid().ToString('N').Substring(0, 8)
$env:POSTGRES_PASSWORD = [guid]::NewGuid().ToString('N')
docker run -d --name $container -p 127.0.0.1:15432:5432 `
  -e POSTGRES_DB=rag_samples -e POSTGRES_USER=rag_demo -e POSTGRES_PASSWORD `
  pgvector/pgvector:0.8.2-pg17
docker exec $container pg_isready -h 127.0.0.1 -U rag_demo -d rag_samples
```

Repeat `pg_isready` until it reports `accepting connections`. This is a disposable local database: keep the same container between runs to preserve the data. In each exercise's project copy, save the connection string in User Secrets:

```powershell
dotnet user-secrets set 'Postgres:ConnectionString' "Host=127.0.0.1;Port=15432;Database=rag_samples;Username=rag_demo;Password=$env:POSTGRES_PASSWORD"
```

## EXERCISE 1: Replace whole-word matching with PostgreSQL full-text search

Keep `RobotCarAgent` and ask, "How long is Robby's wheel calibration record valid?" Seed PostgreSQL from the same JSON file, then replace the body of `search_keywords` with a parameterized query returning **up to** three passages. Compare which documents match before comparing their ranks.

Copy the corpus into the disposable container and open `psql`:

```powershell
docker cp .\AgentWithInMemoryKeywordRag\data\corpus.json "${container}:/tmp/robby-corpus.json"
docker exec -it $container psql -U rag_demo -d rag_samples -v ON_ERROR_STOP=1
```

Run this initialization SQL. The `passage` column stores the title and body, matching the in-memory search input. This exercise returns that passage without the component label. `pg_read_file` is used only by the local setup account to load the file inside the container; the search itself needs only read access.

```sql
CREATE TABLE IF NOT EXISTS robby_documents (
  id text PRIMARY KEY,
  passage text NOT NULL,
  search_vector tsvector GENERATED ALWAYS AS (to_tsvector('english', passage)) STORED
);

CREATE INDEX IF NOT EXISTS robby_documents_search_idx
  ON robby_documents USING gin (search_vector);

INSERT INTO robby_documents (id, passage)
SELECT "Id", "Title" || chr(10) || "Text"
FROM jsonb_to_recordset(pg_read_file('/tmp/robby-corpus.json')::jsonb)
	AS doc("Id" text, "Title" text, "Text" text)
ON CONFLICT (id) DO UPDATE SET passage = EXCLUDED.passage;
```

Use this SQL in the tool; bind `$1` to `string.Join(" ", keywords)` to preserve the existing tool signature:

```sql
SELECT id, passage
FROM robby_documents
CROSS JOIN websearch_to_tsquery('english', $1) AS q(query)
WHERE search_vector @@ q.query
ORDER BY ts_rank_cd(search_vector, q.query) DESC, id
LIMIT 3;
```

**Try the same keywords in both tools:** pass `["wheel", "diagnostic"]`. The in-memory counter accepts **either** whole word: `wheel` matches the three calibration documents, and `diagnostic` matches `[doc-4]`. Four documents qualify, but the tool returns at most three. The SQL tool joins the terms as `wheel diagnostic`; `websearch_to_tsquery` treats the space as **AND**, so no document matches. Bind `$1` to `wheel OR diagnostic` instead to let either term qualify. The returned documents and their order can still differ: PostgreSQL ranks stemmed terms with `ts_rank_cd`, not by counting whole-word occurrences.

For a local C# tool, install `Npgsql` and use the connection setup below (omit `UseVector` for keyword search). **Bonus:** reproduce the former MCP version by putting the query in a read-only Toolbox `postgres-sql` tool and registering that discovered tool instead of the local function. With either approach, try `wheel calibration`, then `warranty`; the first should retrieve the three calibration documents, and the second should return no evidence.

## EXERCISE 2: Persist document embeddings with pgvector

Keep `MaintenanceAgent`, its wheel-adjustment question, and `search_documents`. Replace the in-memory document vectors with pgvector rows, then run the sample twice against the same database. Count how many document embeddings are generated on each run; the query still needs a fresh embedding both times.

Run this SQL in `psql` before opening the vector-enabled connection:

```sql
CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE IF NOT EXISTS robby_embeddings (
  model text NOT NULL,
  id text NOT NULL,
  passage text NOT NULL,
  embedding vector(1536) NOT NULL,
  PRIMARY KEY (model, id)
);
```

Requirements (NuGet packages), from the vector project copy:

```powershell
dotnet add package Npgsql
dotnet add package Pgvector
```

In `Program.cs`, add `using Npgsql;`, `using Pgvector;`, and `using Pgvector.Npgsql;`. After loading the existing User Secrets configuration, open the connection and keep it alive until the agent finishes:

```csharp
var connectionString = configuration["Postgres:ConnectionString"]
  ?? throw new InvalidOperationException("Set the Postgres:ConnectionString user secret.");
var database = new NpgsqlDataSourceBuilder(connectionString);
database.UseVector();
await using var dataSource = database.Build();
await using var connection = await dataSource.OpenConnectionAsync();
```

For each document, read its saved passage by `(model, id)`. Skip the embedding call if it matches the current title and body joined by a newline; otherwise, embed the new passage, wrap the vector in `new Vector(embedding)`, and use this parameterized upsert (model, ID, passage, vector):

```sql
INSERT INTO robby_embeddings (model, id, passage, embedding)
VALUES ($1, $2, $3, $4)
ON CONFLICT (model, id) DO UPDATE
SET passage = EXCLUDED.passage, embedding = EXCLUDED.embedding;
```

Inside `search_documents`, embed the question using the same model and dimensions as the documents. Bind the model, query vector, and current corpus IDs (`string[]`) to this query, then return the IDs and passages, not the vectors:

```sql
SELECT id, passage, embedding <=> $2 AS distance
FROM robby_embeddings
WHERE model = $1 AND id = ANY($3)
ORDER BY distance, id
LIMIT 3;
```

Use `text-embedding-ada-002` or `text-embedding-3-small` at its default size for this 1,536-dimension schema. The `<=>` operator returns cosine distance, so lower scores are closer. With a fresh database, expect eight document embeddings on the first run and zero on the second. Change one passage and run again: only that document should be re-embedded.

When both exercises are complete, remove the disposable container and its data volume with `docker rm -f -v $container`.