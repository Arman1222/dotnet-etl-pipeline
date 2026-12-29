using System.Globalization;
using EtlPipeline.App.Models;
using EtlPipeline.App.Security;

namespace EtlPipeline.App.Pipeline;

public sealed record CleanseOutcome(
    CleanTransaction? Clean,
    RejectedRow? Rejected,
    bool IsDuplicate
);

public sealed class DataCleanser
{
    private readonly HashSet<string> _seenIds = new(StringComparer.OrdinalIgnoreCase);

    public CleanseOutcome Process(RawTransactionRow raw)
    {
        var txId = raw.TransactionId.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(txId))
        {
            return Reject(raw, "Missing TransactionId");
        }

        if (!_seenIds.Add(txId))
        {
            return new CleanseOutcome(null, null, IsDuplicate: true);
        }

        var email = raw.CustomerEmail.Trim().ToLowerInvariant();
        if (!email.Contains('@') || !email.Contains('.'))
        {
            return Reject(raw, "Invalid CustomerEmail format");
        }

        if (!decimal.TryParse(raw.AmountRaw.Trim().Replace(",", ""), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
        {
            return Reject(raw, "Amount must be a positive decimal");
        }

        if (!DateTimeOffset.TryParse(raw.TransactionDateRaw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var txDate))
        {
            return Reject(raw, "Invalid TransactionDate");
        }

        var currency = string.IsNullOrWhiteSpace(raw.Currency) ? "IDR" : raw.Currency.Trim().ToUpperInvariant();
        var account = raw.AccountNumber.Trim();

        var clean = new CleanTransaction(
            txId,
            PiiMasker.MaskEmail(email),
            PiiMasker.MaskAccount(account),
            PiiMasker.Sha256Hex($"{email}|{account}"),
            amount,
            currency,
            txDate.ToUniversalTime(),
            string.IsNullOrWhiteSpace(raw.SourceSystem) ? "UNKNOWN" : raw.SourceSystem.Trim().ToUpperInvariant()
        );

        return new CleanseOutcome(clean, null, IsDuplicate: false);
    }

    private static CleanseOutcome Reject(RawTransactionRow raw, string reason) =>
        new(null, new RejectedRow(
            raw.LineNumber,
            raw.TransactionId.Trim(),
            reason,
            $"{PiiMasker.MaskEmail(raw.CustomerEmail)}|{PiiMasker.MaskAccount(raw.AccountNumber)}|{raw.AmountRaw}"
        ), IsDuplicate: false);
}
