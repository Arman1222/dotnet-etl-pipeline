# .NET ETL & Data Integration Pipeline

A clean, production-inspired **.NET** ETL & Data Engineering showcase covering:

- **Extract & Streaming Ingestion**: Async streaming CSV reader (`IAsyncEnumerable<T>`).
- **Data Cleansing & Idempotency**: Whitespace/casing normalization, validation, deduplication by `TransactionId`, and Dead-Letter Queue (`rejected_rows.json`).
- **Data Security**: PII masking (`MaskEmail`, `MaskAccount`), deterministic SHA-256 PII hashing, and batch SHA-256 integrity checksums.
- **T-SQL Data Architecture**: Staging & Fact tables, non-clustered covering index, idempotent `MERGE` upsert stored procedure (`dbo.usp_MergeTransactions`), and `SUM() OVER` window function analytics in [`sql/01_schema_and_merge.sql`](src/EtlPipeline.App/sql/01_schema_and_merge.sql).

## Quick Start
```bash
dotnet test
dotnet run --project src/EtlPipeline.App
```
