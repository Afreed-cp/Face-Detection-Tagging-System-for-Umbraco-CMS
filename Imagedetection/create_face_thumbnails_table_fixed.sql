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
    
    -- Add foreign key constraints after table creation
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_People 
    FOREIGN KEY (PersonId) REFERENCES People(Id) ON DELETE CASCADE;
    
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_FaceTags 
    FOREIGN KEY (FaceTagId) REFERENCES FaceTags(Id) ON DELETE CASCADE;
    
    -- Create indexes
    CREATE INDEX IX_FaceThumbnails_PersonId ON FaceThumbnails(PersonId);
    CREATE INDEX IX_FaceThumbnails_FaceTagId ON FaceThumbnails(FaceTagId);
    CREATE INDEX IX_FaceThumbnails_IsPrimary ON FaceThumbnails(IsPrimary);
    
    PRINT 'FaceThumbnails table created successfully!';
END
ELSE
BEGIN
    PRINT 'FaceThumbnails table already exists.';
END
GO

-- Update People table to add more fields for better person management
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('People') AND name = 'PrimaryThumbnailId')
BEGIN
    ALTER TABLE People ADD PrimaryThumbnailId INT NULL;
    ALTER TABLE People ADD LastSeenDate DATETIME2 NULL;
    ALTER TABLE People ADD RecognitionCount INT NOT NULL DEFAULT 0;
    PRINT 'People table updated with new columns!';
END
ELSE
BEGIN
    PRINT 'People table already has the new columns.';
END
GO

PRINT 'All face thumbnail tables have been created successfully!'; 