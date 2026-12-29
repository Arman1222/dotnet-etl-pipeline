-- T-SQL Staging, Idempotent MERGE Upsert, Data Cleansing & Analytics
CREATE SCHEMA stg;
GO

CREATE TABLE stg.Transactions (
    TransactionId       NVARCHAR(64)    NOT NULL,
    CustomerEmailMasked NVARCHAR(255)   NOT NULL,
    AccountNumberMasked NVARCHAR(64)    NOT NULL,
    PiiHash             CHAR(64)        NOT NULL,
    Amount              DECIMAL(18, 2)  NOT NULL,
    Currency            CHAR(3)         NOT NULL,
    TransactionDateUtc  DATETIMEOFFSET  NOT NULL,
    SourceSystem        NVARCHAR(64)    NOT NULL,
    BatchId             UNIQUEIDENTIFIER NOT NULL,
    LoadedAtUtc         DATETIMEOFFSET  NOT NULL DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.FactTransactions (
    TransactionId       NVARCHAR(64)    NOT NULL PRIMARY KEY,
    CustomerEmailMasked NVARCHAR(255)   NOT NULL,
    AccountNumberMasked NVARCHAR(64)    NOT NULL,
    PiiHash             CHAR(64)        NOT NULL,
    Amount              DECIMAL(18, 2)  NOT NULL,
    Currency            CHAR(3)         NOT NULL,
    TransactionDateUtc  DATETIMEOFFSET  NOT NULL,
    SourceSystem        NVARCHAR(64)    NOT NULL,
    UpdatedAtUtc        DATETIMEOFFSET  NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE NONCLUSTERED INDEX IX_FactTransactions_Date_Source
    ON dbo.FactTransactions (TransactionDateUtc, SourceSystem)
    INCLUDE (Amount, Currency);
GO

CREATE TABLE dbo.IngestionAuditLog (
    BatchId             UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    BatchChecksumSha256 CHAR(64)         NOT NULL,
    TotalRead           INT              NOT NULL,
    CleanCount          INT              NOT NULL,
    DuplicateCount      INT              NOT NULL,
    RejectedCount       INT              NOT NULL,
    ExecutedAtUtc       DATETIMEOFFSET   NOT NULL
);
GO

CREATE OR ALTER PROCEDURE dbo.usp_MergeTransactions
    @BatchId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    ;WITH DeduplicatedStage AS (
        SELECT *,
               ROW_NUMBER() OVER (PARTITION BY TransactionId ORDER BY LoadedAtUtc DESC) AS rn
        FROM stg.Transactions
        WHERE BatchId = @BatchId
          AND Amount > 0
    )
    MERGE dbo.FactTransactions AS tgt
    USING (SELECT * FROM DeduplicatedStage WHERE rn = 1) AS src
        ON tgt.TransactionId = src.TransactionId
    WHEN MATCHED THEN
        UPDATE SET
            tgt.Amount = src.Amount,
            tgt.Currency = src.Currency,
            tgt.TransactionDateUtc = src.TransactionDateUtc,
            tgt.SourceSystem = src.SourceSystem,
            tgt.UpdatedAtUtc = SYSUTCDATETIME()
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (TransactionId, CustomerEmailMasked, AccountNumberMasked, PiiHash, Amount, Currency, TransactionDateUtc, SourceSystem)
        VALUES (src.TransactionId, src.CustomerEmailMasked, src.AccountNumberMasked, src.PiiHash, src.Amount, src.Currency, src.TransactionDateUtc, src.SourceSystem);

    COMMIT TRAN;
END;
GO

-- Example T-SQL Window Function Analytics: Running Total by Source System
SELECT
    TransactionId,
    SourceSystem,
    TransactionDateUtc,
    Amount,
    SUM(Amount) OVER (
        PARTITION BY SourceSystem
        ORDER BY TransactionDateUtc
        ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
    ) AS RunningTotalAmount
FROM dbo.FactTransactions;
GO
