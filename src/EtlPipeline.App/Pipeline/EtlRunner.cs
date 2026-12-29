using System.Runtime.CompilerServices;
using System.Text.Json;
using EtlPipeline.App.Models;
using EtlPipeline.App.Security;

namespace EtlPipeline.App.Pipeline;

public sealed class EtlRunner
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public async Task<IngestionAuditSummary> RunAsync(string csvPath, string outputDir, CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputDir);

        var rawBytes = await File.ReadAllBytesAsync(csvPath, ct);
        var checksum = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(rawBytes));

        var cleanser = new DataCleanser();
        var cleanList = new List<CleanTransaction>();
        var rejectedList = new List<RejectedRow>();
        var totalRead = 0;
        var duplicateCount = 0;

        await foreach (var row in ExtractCsvAsync(csvPath, ct))
        {
            totalRead++;
            var outcome = cleanser.Process(row);
            if (outcome.IsDuplicate)
            {
                duplicateCount++;
            }
            else if (outcome.Rejected is not null)
            {
                rejectedList.Add(outcome.Rejected);
            }
            else if (outcome.Clean is not null)
            {
                cleanList.Add(outcome.Clean);
            }
        }

        var summary = new IngestionAuditSummary(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            checksum,
            totalRead,
            cleanList.Count,
            duplicateCount,
            rejectedList.Count
        );

        await File.WriteAllTextAsync(Path.Combine(outputDir, "clean_transactions.json"), JsonSerializer.Serialize(cleanList, JsonOpts), ct);
        await File.WriteAllTextAsync(Path.Combine(outputDir, "rejected_rows.json"), JsonSerializer.Serialize(rejectedList, JsonOpts), ct);
        await File.WriteAllTextAsync(Path.Combine(outputDir, "audit_summary.json"), JsonSerializer.Serialize(summary, JsonOpts), ct);

        return summary;
    }

    private static async IAsyncEnumerable<RawTransactionRow> ExtractCsvAsync(
        string csvPath,
        [EnumeratorCancellation] CancellationToken ct)
    {
        using var reader = new StreamReader(csvPath);
        _ = await reader.ReadLineAsync(ct); // skip header
        var lineNo = 1;

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            lineNo++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            var cols = line.Split(',');
            string Col(int idx) => idx < cols.Length ? cols[idx] : string.Empty;

            yield return new RawTransactionRow(
                lineNo,
                Col(0),
                Col(1),
                Col(2),
                Col(3),
                Col(4),
                Col(5),
                Col(6)
            );
        }
    }
}
