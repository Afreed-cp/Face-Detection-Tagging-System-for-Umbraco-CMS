-- Create FaceDetections table in existing database
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FaceDetections')
BEGIN
    CREATE TABLE FaceDetections (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ImagePath NVARCHAR(500) NOT NULL,
        ImageId INT NULL,
        CreatedDate DATETIME2 NOT NULL,
        ProcessedDate DATETIME2 NULL,
        IsProcessed BIT NOT NULL DEFAULT 0,
        ErrorMessage NVARCHAR(MAX) NULL
    );
    
    CREATE INDEX IX_FaceDetections_ImageId ON FaceDetections(ImageId);
    CREATE INDEX IX_FaceDetections_CreatedDate ON FaceDetections(CreatedDate);
    PRINT 'FaceDetections table created successfully!';
END
ELSE
BEGIN
    PRINT 'FaceDetections table already exists.';
END
GO

-- Create People table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'People')
BEGIN
    CREATE TABLE People (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL,
        Email NVARCHAR(255) NULL,
        CreatedDate DATETIME2 NOT NULL,
        TotalTags INT NOT NULL DEFAULT 0
    );
    
    CREATE INDEX IX_People_Name ON People(Name);
    CREATE INDEX IX_People_Email ON People(Email);
    PRINT 'People table created successfully!';
END
ELSE
BEGIN
    PRINT 'People table already exists.';
END
GO

-- Create FaceTags table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FaceTags')
BEGIN
    CREATE TABLE FaceTags (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        FaceDetectionId INT NOT NULL,
        PersonName NVARCHAR(100) NOT NULL,
        PersonEmail NVARCHAR(255) NULL,
        X INT NOT NULL,
        Y INT NOT NULL,
        Width INT NOT NULL,
        Height INT NOT NULL,
        Confidence FLOAT NOT NULL,
        TaggedBy NVARCHAR(100) NOT NULL,
        TaggedDate DATETIME2 NOT NULL,
        IsConfirmed BIT NOT NULL DEFAULT 0,
        CONSTRAINT FK_FaceTags_FaceDetections FOREIGN KEY (FaceDetectionId) 
            REFERENCES FaceDetections(Id) ON DELETE CASCADE
    );
    PRINT 'FaceTags table created successfully!';
END
ELSE
BEGIN
    PRINT 'FaceTags table already exists.';
END
GO

PRINT 'All face detection tables have been created successfully!'; 