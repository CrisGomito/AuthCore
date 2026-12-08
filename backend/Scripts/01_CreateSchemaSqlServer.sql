-- Script T-SQL idempotente para SQL Server Express / LocalDB
-- Opcional si prefieres ejecutar 'Update-Database' desde Visual Studio Community 2026

IF DB_ID(N'AuthSessionDb') IS NULL
BEGIN
    CREATE DATABASE [AuthSessionDb];
END
GO

USE [AuthSessionDb];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Users] (
        [Id]                  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [FullName]            NVARCHAR(100) NOT NULL,
        [Email]               NVARCHAR(160) NOT NULL,
        [PasswordHash]        NVARCHAR(512) NOT NULL,
        [Role]                NVARCHAR(30)  NOT NULL CONSTRAINT DF_Users_Role DEFAULT (N'User'),
        [IsActive]            BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        [FailedLoginAttempts] INT           NOT NULL CONSTRAINT DF_Users_Failed DEFAULT (0),
        [LockoutEndUtc]       DATETIME2     NULL,
        [CreatedAtUtc]        DATETIME2     NOT NULL CONSTRAINT DF_Users_Created DEFAULT (GETUTCDATE()),
        [UpdatedAtUtc]        DATETIME2     NULL
    );

    CREATE UNIQUE INDEX [IX_Users_Email_Unique] ON [dbo].[Users]([Email]);
END
GO

IF OBJECT_ID(N'dbo.UserSessions', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[UserSessions] (
        [Id]                BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId]            INT           NOT NULL,
        [SessionTokenHash]  NVARCHAR(128) NOT NULL,
        [IpAddress]         NVARCHAR(64)  NULL,
        [UserAgent]         NVARCHAR(300) NULL,
        [CreatedAtUtc]      DATETIME2     NOT NULL CONSTRAINT DF_UserSessions_Created DEFAULT (GETUTCDATE()),
        [LastActivityAtUtc] DATETIME2     NOT NULL CONSTRAINT DF_UserSessions_Activity DEFAULT (GETUTCDATE()),
        [ExpiresAtUtc]      DATETIME2     NOT NULL,
        [IsRevoked]         BIT           NOT NULL CONSTRAINT DF_UserSessions_Revoked DEFAULT (0),
        [RevokedAtUtc]      DATETIME2     NULL,
        [RevocationReason]  NVARCHAR(120) NULL,
        CONSTRAINT [FK_UserSessions_Users_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users]([Id]) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX [IX_UserSessions_TokenHash_Unique] ON [dbo].[UserSessions]([SessionTokenHash]);
    CREATE INDEX [IX_UserSessions_UserId_IsRevoked] ON [dbo].[UserSessions]([UserId], [IsRevoked]);
END
GO

IF OBJECT_ID(N'dbo.AuthAuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AuthAuditLogs] (
        [Id]           BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId]       INT           NULL,
        [EventType]    NVARCHAR(60)  NOT NULL,
        [Detail]       NVARCHAR(250) NOT NULL,
        [IpAddress]    NVARCHAR(64)  NULL,
        [CreatedAtUtc] DATETIME2     NOT NULL CONSTRAINT DF_AuthAuditLogs_Created DEFAULT (GETUTCDATE()),
        CONSTRAINT [FK_AuthAuditLogs_Users_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[Users]([Id]) ON DELETE SET NULL
    );

    CREATE INDEX [IX_AuthAuditLogs_UserId] ON [dbo].[AuthAuditLogs]([UserId]);
END
GO
