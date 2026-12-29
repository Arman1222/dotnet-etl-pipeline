using EtlPipeline.App.Models;
using EtlPipeline.App.Pipeline;
using EtlPipeline.App.Security;

namespace EtlPipeline.Tests;

public class EtlPipelineTests
{
    [Fact]
    public void PiiMasker_MasksEmailAndAccountProperly()
    {
        Assert.Equal("b***o@example.com", PiiMasker.MaskEmail("budi.santoso@example.com"));
        Assert.Equal("******7890", PiiMasker.MaskAccount("1234567890"));
    }

    [Fact]
    public void DataCleanser_NormalizesDeduplicatesAndRejectsInvalidRows()
    {
        var cleanser = new DataCleanser();

        var valid = cleanser.Process(new RawTransactionRow(2, " tx-1 ", "User@Test.com", "12345678", "50000", "idr", "2026-12-01T00:00:00Z", "core"));
        Assert.NotNull(valid.Clean);
        Assert.Equal("TX-1", valid.Clean!.TransactionId);
        Assert.Equal("IDR", valid.Clean.Currency);
        Assert.Equal("CORE", valid.Clean.SourceSystem);

        var dup = cleanser.Process(new RawTransactionRow(3, "TX-1", "User@Test.com", "12345678", "50000", "idr", "2026-12-01T00:00:00Z", "core"));
        Assert.True(dup.IsDuplicate);

        var badAmount = cleanser.Process(new RawTransactionRow(4, "TX-2", "User@Test.com", "12345678", "-10", "IDR", "2026-12-01T00:00:00Z", "core"));
        Assert.NotNull(badAmount.Rejected);
        Assert.Equal("Amount must be a positive decimal", badAmount.Rejected!.Reason);
    }

    [Fact]
    public async Task EtlRunner_ProcessesSampleBatchEndToEnd()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "etl_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            var csvPath = Path.Combine(tempDir, "input.csv");
            var outDir = Path.Combine(tempDir, "out");
            Directory.CreateDirectory(tempDir);

            await File.WriteAllTextAsync(csvPath, """
                TransactionId,CustomerEmail,AccountNumber,Amount,Currency,TransactionDate,SourceSystem
                tx-1001,budi@example.com,1234567890,1500000,idr,2026-12-01T08:30:00Z,core_banking
                tx-1001,budi@example.com,1234567890,1500000,idr,2026-12-01T08:30:00Z,core_banking
                tx-1002,bad-email,1234567890,1500000,idr,2026-12-01T08:30:00Z,core_banking
                """);

            var runner = new EtlRunner();
            var summary = await runner.RunAsync(csvPath, outDir);

            Assert.Equal(3, summary.TotalRead);
            Assert.Equal(1, summary.CleanCount);
            Assert.Equal(1, summary.DuplicateCount);
            Assert.Equal(1, summary.RejectedCount);
            Assert.True(File.Exists(Path.Combine(outDir, "clean_transactions.json")));
            Assert.True(File.Exists(Path.Combine(outDir, "rejected_rows.json")));
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
