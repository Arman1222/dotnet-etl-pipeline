namespace EtlPipeline.App.Models;

public sealed record RawTransactionRow(
    int LineNumber,
    string TransactionId,
    string CustomerEmail,
    string AccountNumber,
    string AmountRaw,
    string Currency,
    string TransactionDateRaw,
    string SourceSystem
);

public sealed record CleanTransaction(
    string TransactionId,
    string CustomerEmailMasked,
    string AccountNumberMasked,
    string PiiHash,
    decimal Amount,
    string Currency,
    DateTimeOffset TransactionDateUtc,
    string SourceSystem
);

public sealed record RejectedRow(
    int LineNumber,
    string TransactionId,
    string Reason,
    string RawPayloadMasked
);

public sealed record IngestionAuditSummary(
    Guid BatchId,
    DateTimeOffset ExecutedAtUtc,
    string BatchChecksumSha256,
    int TotalRead,
    int CleanCount,
    int DuplicateCount,
    int RejectedCount
);
