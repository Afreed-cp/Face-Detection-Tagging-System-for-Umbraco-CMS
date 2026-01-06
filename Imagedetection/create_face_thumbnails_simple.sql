USE Facedetection;
GO

-- Create FaceThumbnails table for storing individual face images
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FaceThumbnails')
BEGIN
    CREATE TABLE FaceThumbnails (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        PersonId INT NOT NULL,
        FaceTagId INT NOT NULL,
        ThumbnailPath NVARCHAR(500) NOT NULL,
        ThumbnailUrl NVARCHAR(500) NULL,
        FaceEncoding VARBINARY(MAX) NULL, -- For future face recognition
        Confidence FLOAT NOT NULL,
        CreatedDate DATETIME2 NOT NULL,
        IsPrimary BIT NOT NULL DEFAULT 0 -- Primary thumbnail for the person
    );
    
    PRINT 'FaceThumbnails table created successfully!';
END
ELSE
BEGIN
    PRINT 'FaceThumbnails table already exists.';
END
GO

-- Add foreign key constraints
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_FaceThumbnails_People')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_People 
    FOREIGN KEY (PersonId) REFERENCES dbo.People(Id) ON DELETE CASCADE;
    PRINT 'FK_FaceThumbnails_People constraint added successfully!';
END
ELSE
BEGIN
    PRINT 'FK_FaceThumbnails_People constraint already exists.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_FaceThumbnails_FaceTags')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_FaceTags 
    FOREIGN KEY (FaceTagId) REFERENCES dbo.FaceTags(Id) ON DELETE CASCADE;
    PRINT 'FK_FaceThumbnails_FaceTags constraint added successfully!';
END
ELSE
BEGIN
    PRINT 'FK_FaceThumbnails_FaceTags constraint already exists.';
END
GO

-- Create indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_FaceThumbnails_PersonId')
BEGIN
    CREATE INDEX IX_FaceThumbnails_PersonId ON FaceThumbnails(PersonId);
    PRINT 'IX_FaceThumbnails_PersonId index created successfully!';
END
ELSE
BEGIN
    PRINT 'IX_FaceThumbnails_PersonId index already exists.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_FaceThumbnails_FaceTagId')
BEGIN
    CREATE INDEX IX_FaceThumbnails_FaceTagId ON FaceThumbnails(FaceTagId);
    PRINT 'IX_FaceThumbnails_FaceTagId index created successfully!';
END
ELSE
BEGIN
    PRINT 'IX_FaceThumbnails_FaceTagId index already exists.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_FaceThumbnails_IsPrimary')
BEGIN
    CREATE INDEX IX_FaceThumbnails_IsPrimary ON FaceThumbnails(IsPrimary);
    PRINT 'IX_FaceThumbnails_IsPrimary index created successfully!';
END
ELSE
BEGIN
    PRINT 'IX_FaceThumbnails_IsPrimary index already exists.';
END
GO

-- Update People table to add more fields for better person management
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('People') AND name = 'PrimaryThumbnailId')
BEGIN
    ALTER TABLE People ADD PrimaryThumbnailId INT NULL;
    PRINT 'PrimaryThumbnailId column added to People table!';
END
ELSE
BEGIN
    PRINT 'PrimaryThumbnailId column already exists in People table.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('People') AND name = 'LastSeenDate')
BEGIN
    ALTER TABLE People ADD LastSeenDate DATETIME2 NULL;
    PRINT 'LastSeenDate column added to People table!';
END
ELSE
BEGIN
    PRINT 'LastSeenDate column already exists in People table.';
END
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('People') AND name = 'RecognitionCount')
BEGIN
    ALTER TABLE People ADD RecognitionCount INT NOT NULL DEFAULT 0;
    PRINT 'RecognitionCount column added to People table!';
END
ELSE
BEGIN
    PRINT 'RecognitionCount column already exists in People table.';
END
GO

PRINT 'All face thumbnail tables and columns have been created successfully!'; 