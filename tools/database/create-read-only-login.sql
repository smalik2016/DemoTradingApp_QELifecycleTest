SET NOCOUNT ON;
DECLARE @readerPassword nvarchar(128) = N'$(ReaderPassword)';
DECLARE @statement nvarchar(max);

IF SUSER_ID(N'trading_reader') IS NULL
BEGIN
    SET @statement = N'CREATE LOGIN [trading_reader] WITH PASSWORD = ' + QUOTENAME(@readerPassword, '''') + N', CHECK_POLICY = ON;';
    EXEC sys.sp_executesql @statement;
END
ELSE
BEGIN
    SET @statement = N'ALTER LOGIN [trading_reader] WITH PASSWORD = ' + QUOTENAME(@readerPassword, '''') + N', CHECK_POLICY = ON;';
    EXEC sys.sp_executesql @statement;
END;

USE [DemoTrading];
IF USER_ID(N'trading_reader') IS NULL
    CREATE USER [trading_reader] FOR LOGIN [trading_reader];
GRANT SELECT ON OBJECT::dbo.Accounts TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.Instruments TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.TradingLimits TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.Orders TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.Fills TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.Positions TO [trading_reader];
GRANT SELECT ON OBJECT::dbo.AuditEvents TO [trading_reader];
GRANT CONNECT TO [trading_reader];
