-- Migration 03: Add ResolutionNotes column to dbo.ModerationReports for audit & moderation history
USE [FoundrLinkDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS 
    WHERE TABLE_SCHEMA = 'dbo'
      AND TABLE_NAME = 'ModerationReports'
      AND COLUMN_NAME = 'ResolutionNotes'
)
BEGIN
    ALTER TABLE dbo.ModerationReports ADD ResolutionNotes NVARCHAR(1000) NULL;
    PRINT 'ResolutionNotes column added to dbo.ModerationReports.';
END
GO
