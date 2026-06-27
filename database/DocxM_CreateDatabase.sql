-- ============================================================
--  DocxM - Database Creation Script
--  Target: SQL Server (2019+)
--  Tables:
--    1. AppUsers
--    2. Subjects
--    3. Chapters
--    4. Documents
--    5. DocumentChunks
--    6. EmbeddingModels
--    7. DocumentEmbeddings
--    8. ChatConversations
--    9. ChatMessages
--   10. ChatCitations
-- ============================================================

USE master;
GO

-- Create database if not exists
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name = N'DocxM')
BEGIN
    CREATE DATABASE DocxM;
    PRINT 'Database [DocxM] created.';
END
ELSE
    PRINT 'Database [DocxM] already exists - skipping creation.';
GO

USE DocxM;
GO

-- ============================================================
--  1. AppUsers
-- ============================================================
IF OBJECT_ID(N'dbo.AppUsers', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppUsers (
        UserId              INT             NOT NULL IDENTITY(1,1),
        UserName            NVARCHAR(100)   NOT NULL,
        NormalizedUserName  NVARCHAR(100)   NOT NULL,
        Email               NVARCHAR(256)   NOT NULL,
        NormalizedEmail     NVARCHAR(256)   NOT NULL,
        FullName            NVARCHAR(150)   NOT NULL,
        PasswordHash        NVARCHAR(500)   NOT NULL,
        Role                NVARCHAR(20)    NOT NULL CONSTRAINT DF_AppUsers_Role     DEFAULT (N'Student'),
        IsActive            BIT             NOT NULL CONSTRAINT DF_AppUsers_IsActive  DEFAULT (1),
        CreatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_AppUsers_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_AppUsers PRIMARY KEY CLUSTERED (UserId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_AppUsers_NormalizedUserName ON dbo.AppUsers (NormalizedUserName);
    CREATE UNIQUE NONCLUSTERED INDEX UX_AppUsers_NormalizedEmail    ON dbo.AppUsers (NormalizedEmail);
    PRINT 'Table [AppUsers] created.';
END
ELSE
BEGIN
    -- Thêm cột Role nếu chưa tồn tại (migration bản cũ)
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AppUsers') AND name = 'Role')
        ALTER TABLE dbo.AppUsers ADD Role NVARCHAR(20) NOT NULL CONSTRAINT DF_AppUsers_Role DEFAULT (N'Student');
    PRINT 'Table [AppUsers] already exists - role column ensured.';
END;
GO

-- ============================================================
--  2. Subjects
-- ============================================================
IF OBJECT_ID(N'dbo.Subjects', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Subjects (
        SubjectId       INT             NOT NULL IDENTITY(1,1),
        Code            NVARCHAR(50)    NOT NULL,
        Name            NVARCHAR(200)   NOT NULL,
        Description     NVARCHAR(1000)  NULL,
        IsActive        BIT             NOT NULL CONSTRAINT DF_Subjects_IsActive  DEFAULT (1),
        CreatedAt       DATETIME2(0)    NOT NULL CONSTRAINT DF_Subjects_CreatedAt DEFAULT (sysutcdatetime()),
        CreatedByUserId INT             NULL,
        CONSTRAINT PK_Subjects        PRIMARY KEY CLUSTERED (SubjectId),
        CONSTRAINT FK_Subjects_AppUsers FOREIGN KEY (CreatedByUserId) REFERENCES dbo.AppUsers (UserId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_Subjects_Code           ON dbo.Subjects (Code);
    CREATE NONCLUSTERED INDEX       IX_Subjects_CreatedByUserId ON dbo.Subjects (CreatedByUserId);
    PRINT 'Table [Subjects] created.';
END
ELSE PRINT 'Table [Subjects] already exists - skipping.';
GO

-- ============================================================
--  3. Chapters
-- ============================================================
IF OBJECT_ID(N'dbo.Chapters', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Chapters (
        ChapterId       INT             NOT NULL IDENTITY(1,1),
        SubjectId       INT             NOT NULL,
        Title           NVARCHAR(250)   NOT NULL,
        ChapterNumber   INT             NOT NULL,
        Description     NVARCHAR(1000)  NULL,
        SortOrder       INT             NOT NULL,
        CreatedAt       DATETIME2(0)    NOT NULL CONSTRAINT DF_Chapters_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_Chapters          PRIMARY KEY CLUSTERED (ChapterId),
        CONSTRAINT FK_Chapters_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects (SubjectId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_Chapters_SubjectId_ChapterNumber ON dbo.Chapters (SubjectId, ChapterNumber);
    CREATE NONCLUSTERED INDEX        IX_Chapters_SubjectId               ON dbo.Chapters (SubjectId);
    PRINT 'Table [Chapters] created.';
END
ELSE PRINT 'Table [Chapters] already exists - skipping.';
GO

-- ============================================================
--  4. Documents
-- ============================================================
IF OBJECT_ID(N'dbo.Documents', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Documents (
        DocumentId          INT             NOT NULL IDENTITY(1,1),
        SubjectId           INT             NOT NULL,
        ChapterId           INT             NULL,
        UploadedByUserId    INT             NULL,
        Title               NVARCHAR(250)   NOT NULL,
        Description         NVARCHAR(1000)  NULL,
        OriginalFileName    NVARCHAR(260)   NOT NULL,
        StoredFileName      NVARCHAR(260)   NOT NULL,
        StoragePath         NVARCHAR(500)   NOT NULL,
        ContentType         NVARCHAR(150)   NOT NULL,
        FileExtension       NVARCHAR(20)    NOT NULL,
        FileSizeBytes       BIGINT          NOT NULL,
        ProcessingStatus    NVARCHAR(50)    NOT NULL CONSTRAINT DF_Documents_ProcessingStatus DEFAULT (N'Uploaded'),
        ChunkCount          INT             NOT NULL CONSTRAINT DF_Documents_ChunkCount        DEFAULT (0),
        FileHash            NVARCHAR(64)    NULL,
        UploadedAt          DATETIME2(0)    NOT NULL CONSTRAINT DF_Documents_UploadedAt        DEFAULT (sysutcdatetime()),
        UpdatedAt           DATETIME2(0)    NULL,
        CONSTRAINT PK_Documents         PRIMARY KEY CLUSTERED (DocumentId),
        CONSTRAINT FK_Documents_Subjects FOREIGN KEY (SubjectId)        REFERENCES dbo.Subjects (SubjectId),
        CONSTRAINT FK_Documents_Chapters FOREIGN KEY (ChapterId)        REFERENCES dbo.Chapters (ChapterId),
        CONSTRAINT FK_Documents_AppUsers FOREIGN KEY (UploadedByUserId) REFERENCES dbo.AppUsers (UserId)
    );
    CREATE NONCLUSTERED INDEX IX_Documents_SubjectId        ON dbo.Documents (SubjectId);
    CREATE NONCLUSTERED INDEX IX_Documents_ChapterId        ON dbo.Documents (ChapterId);
    CREATE NONCLUSTERED INDEX IX_Documents_UploadedByUserId ON dbo.Documents (UploadedByUserId);
    CREATE NONCLUSTERED INDEX IX_Documents_ProcessingStatus ON dbo.Documents (ProcessingStatus);
    PRINT 'Table [Documents] created.';
END
ELSE
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Documents') AND name = 'FileHash')
        ALTER TABLE dbo.Documents ADD FileHash NVARCHAR(64) NULL;
    PRINT 'Table [Documents] already exists - FileHash column ensured.';
END;
GO

-- ============================================================
--  5. DocumentChunks
-- ============================================================
IF OBJECT_ID(N'dbo.DocumentChunks', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentChunks (
        DocumentChunkId BIGINT          NOT NULL IDENTITY(1,1),
        DocumentId      INT             NOT NULL,
        ChunkIndex      INT             NOT NULL,
        Content         NVARCHAR(MAX)   NOT NULL,
        TokenCount      INT             NULL,
        PageNumber      INT             NULL,
        SectionTitle    NVARCHAR(250)   NULL,
        VectorId        NVARCHAR(100)   NULL,
        CreatedAt       DATETIME2(0)    NOT NULL CONSTRAINT DF_DocumentChunks_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_DocumentChunks           PRIMARY KEY CLUSTERED (DocumentChunkId),
        CONSTRAINT FK_DocumentChunks_Documents  FOREIGN KEY (DocumentId) REFERENCES dbo.Documents (DocumentId) ON DELETE CASCADE
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_DocumentChunks_DocumentId_ChunkIndex ON dbo.DocumentChunks (DocumentId, ChunkIndex);
    PRINT 'Table [DocumentChunks] created.';
END
ELSE PRINT 'Table [DocumentChunks] already exists - skipping.';
GO

-- ============================================================
--  6. EmbeddingModels
-- ============================================================
IF OBJECT_ID(N'dbo.EmbeddingModels', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmbeddingModels (
        EmbeddingModelId    INT             NOT NULL IDENTITY(1,1),
        Provider            NVARCHAR(100)   NOT NULL,
        Name                NVARCHAR(150)   NOT NULL,
        Dimension           INT             NOT NULL,
        IsActive            BIT             NOT NULL CONSTRAINT DF_EmbeddingModels_IsActive  DEFAULT (1),
        CreatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_EmbeddingModels_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_EmbeddingModels PRIMARY KEY CLUSTERED (EmbeddingModelId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_EmbeddingModels_Provider_Name ON dbo.EmbeddingModels (Provider, Name);
    PRINT 'Table [EmbeddingModels] created.';
END
ELSE PRINT 'Table [EmbeddingModels] already exists - skipping.';
GO

-- ============================================================
--  7. DocumentEmbeddings
-- ============================================================
IF OBJECT_ID(N'dbo.DocumentEmbeddings', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.DocumentEmbeddings (
        DocumentEmbeddingId BIGINT          NOT NULL IDENTITY(1,1),
        DocumentChunkId     BIGINT          NOT NULL,
        EmbeddingModelId    INT             NOT NULL,
        VectorJson          NVARCHAR(MAX)   NULL,
        CreatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_DocumentEmbeddings_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_DocumentEmbeddings                PRIMARY KEY CLUSTERED (DocumentEmbeddingId),
        CONSTRAINT FK_DocumentEmbeddings_DocumentChunks  FOREIGN KEY (DocumentChunkId)  REFERENCES dbo.DocumentChunks  (DocumentChunkId) ON DELETE CASCADE,
        CONSTRAINT FK_DocumentEmbeddings_EmbeddingModels FOREIGN KEY (EmbeddingModelId) REFERENCES dbo.EmbeddingModels (EmbeddingModelId)
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_DocumentEmbeddings_Chunk_Model ON dbo.DocumentEmbeddings (DocumentChunkId, EmbeddingModelId);
    PRINT 'Table [DocumentEmbeddings] created.';
END
ELSE PRINT 'Table [DocumentEmbeddings] already exists - skipping.';
GO

-- ============================================================
--  8. ChatConversations
-- ============================================================
IF OBJECT_ID(N'dbo.ChatConversations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatConversations (
        ChatConversationId  INT             NOT NULL IDENTITY(1,1),
        UserId              INT             NOT NULL,
        SubjectId           INT             NULL,
        ChapterId           INT             NULL,
        DocumentId          INT             NULL,
        Title               NVARCHAR(250)   NOT NULL,
        CreatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_ChatConversations_CreatedAt DEFAULT (sysutcdatetime()),
        UpdatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_ChatConversations_UpdatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_ChatConversations         PRIMARY KEY CLUSTERED (ChatConversationId),
        CONSTRAINT FK_ChatConversations_AppUsers FOREIGN KEY (UserId) REFERENCES dbo.AppUsers (UserId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_ChatConversations_UserId ON dbo.ChatConversations (UserId);
    CREATE NONCLUSTERED INDEX IX_ChatConversations_Scope  ON dbo.ChatConversations (UserId, SubjectId, ChapterId, DocumentId);
    PRINT 'Table [ChatConversations] created.';
END
ELSE PRINT 'Table [ChatConversations] already exists - skipping.';
GO

-- ============================================================
--  9. ChatMessages
-- ============================================================
IF OBJECT_ID(N'dbo.ChatMessages', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessages (
        ChatMessageId       BIGINT          NOT NULL IDENTITY(1,1),
        ChatConversationId  INT             NOT NULL,
        UserQuestion        NVARCHAR(1000)  NOT NULL,
        AiAnswer            NVARCHAR(MAX)   NOT NULL,
        CreatedAt           DATETIME2(0)    NOT NULL CONSTRAINT DF_ChatMessages_CreatedAt DEFAULT (sysutcdatetime()),
        CONSTRAINT PK_ChatMessages                   PRIMARY KEY CLUSTERED (ChatMessageId),
        CONSTRAINT FK_ChatMessages_ChatConversations  FOREIGN KEY (ChatConversationId) REFERENCES dbo.ChatConversations (ChatConversationId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_ChatMessages_ConversationId ON dbo.ChatMessages (ChatConversationId);
    PRINT 'Table [ChatMessages] created.';
END
ELSE PRINT 'Table [ChatMessages] already exists - skipping.';
GO

-- ============================================================
-- 10. ChatCitations
-- ============================================================
IF OBJECT_ID(N'dbo.ChatCitations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatCitations (
        ChatCitationId  BIGINT          NOT NULL IDENTITY(1,1),
        ChatMessageId   BIGINT          NOT NULL,
        DocumentId      INT             NOT NULL,
        DocumentChunkId BIGINT          NOT NULL,
        DocumentName    NVARCHAR(260)   NOT NULL,
        PageNumber      INT             NULL,
        Snippet         NVARCHAR(1000)  NOT NULL,
        SimilarityScore FLOAT           NOT NULL,
        CONSTRAINT PK_ChatCitations             PRIMARY KEY CLUSTERED (ChatCitationId),
        CONSTRAINT FK_ChatCitations_ChatMessages FOREIGN KEY (ChatMessageId) REFERENCES dbo.ChatMessages (ChatMessageId) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX IX_ChatCitations_MessageId  ON dbo.ChatCitations (ChatMessageId);
    CREATE NONCLUSTERED INDEX IX_ChatCitations_DocumentId ON dbo.ChatCitations (DocumentId);
    PRINT 'Table [ChatCitations] created.';
END
ELSE PRINT 'Table [ChatCitations] already exists - skipping.';
GO

-- ============================================================
--  Seed: EmbeddingModels
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM dbo.EmbeddingModels)
BEGIN
    INSERT INTO dbo.EmbeddingModels (Provider, Name, Dimension, IsActive) VALUES
        (N'OpenAI', N'text-embedding-3-small', 1536, 1),
        (N'OpenAI', N'text-embedding-3-large', 3072, 1),
        (N'OpenAI', N'text-embedding-ada-002', 1536, 0),
        (N'Google', N'text-embedding-004',      768, 1);
    PRINT 'Seed data inserted into [EmbeddingModels].';
END
GO

-- ============================================================
-- 11. LecturerCourses (Nhiều - Nhiều Giảng viên và Môn học)
-- ============================================================
IF OBJECT_ID(N'dbo.LecturerCourses', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LecturerCourses (
        LecturerCourseId    INT             NOT NULL IDENTITY(1,1),
        UserId              INT             NOT NULL,
        SubjectId           INT             NOT NULL,
        AccessLevel         NVARCHAR(20)    NOT NULL,   -- 'Lecturer' | 'CourseHead'
        CONSTRAINT PK_LecturerCourses         PRIMARY KEY CLUSTERED (LecturerCourseId),
        CONSTRAINT FK_LecturerCourses_AppUsers  FOREIGN KEY (UserId)     REFERENCES dbo.AppUsers  (UserId) ON DELETE CASCADE,
        CONSTRAINT FK_LecturerCourses_Subjects  FOREIGN KEY (SubjectId)  REFERENCES dbo.Subjects  (SubjectId) ON DELETE CASCADE
    );
    CREATE UNIQUE NONCLUSTERED INDEX UX_LecturerCourses_User_Subject ON dbo.LecturerCourses (UserId, SubjectId);
    CREATE NONCLUSTERED INDEX        IX_LecturerCourses_UserId        ON dbo.LecturerCourses (UserId);
    CREATE NONCLUSTERED INDEX        IX_LecturerCourses_SubjectId     ON dbo.LecturerCourses (SubjectId);
    PRINT 'Table [LecturerCourses] created.';
END
ELSE PRINT 'Table [LecturerCourses] already exists - skipping.';
GO

-- ============================================================
--  Seed: Admin user  (REPLACE PasswordHash before deployment!)
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM dbo.AppUsers WHERE NormalizedUserName = N'ADMIN')
BEGIN
    INSERT INTO dbo.AppUsers
        (UserName, NormalizedUserName, Email, NormalizedEmail, FullName, PasswordHash, Role, IsActive)
    VALUES
        (N'admin', N'ADMIN',
         N'admin@docxm.local', N'ADMIN@DOCXM.LOCAL',
         N'System Administrator',
         N'PBKDF2-SHA256.100000.19YIQIThkJevyGmRwzLGPA==.XkzRcBGZHD/dFryuUyu+j3AqJVuqNztE9ec7+PEeq3Q=',
         N'Admin',
         1);
    PRINT 'Seed admin user inserted into [AppUsers].';
END
GO

PRINT '';
PRINT '====================================================';
PRINT '  DocxM database initialised successfully.';
PRINT '====================================================';