using EtlPipeline.App.Pipeline;

var baseDir = AppContext.BaseDirectory;
var csvPath = args.Length > 0
    ? args[0]
    : Path.Combine(Directory.GetCurrentDirectory(), "sample-data", "transactions_raw.csv");

if (!File.Exists(csvPath))
{
    csvPath = Path.Combine(baseDir, "sample-data", "transactions_raw.csv");
}

var outputDir = args.Length > 1
    ? args[1]
    : Path.Combine(Directory.GetCurrentDirectory(), "output");

Console.WriteLine($"[ETL] Reading batch: {csvPath}");
var runner = new EtlRunner();
var summary = await runner.RunAsync(csvPath, outputDir);

Console.WriteLine($"[ETL] BatchId     : {summary.BatchId}");
Console.WriteLine($"[ETL] SHA-256     : {summary.BatchChecksumSha256}");
Console.WriteLine($"[ETL] Total Read  : {summary.TotalRead}");
Console.WriteLine($"[ETL] Clean Rows  : {summary.CleanCount}");
Console.WriteLine($"[ETL] Duplicates  : {summary.DuplicateCount}");
Console.WriteLine($"[ETL] Rejected    : {summary.RejectedCount}");
Console.WriteLine($"[ETL] Output Dir  : {outputDir}");
