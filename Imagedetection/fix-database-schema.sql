-- Fix Database Schema for Face Detection System
-- Run this script in SQL Server Management Studio or your database tool

-- 1. Add PersonId column to FaceTags table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceTags' AND COLUMN_NAME = 'PersonId')
BEGIN
    ALTER TABLE FaceTags 
    ADD PersonId INT NULL;
    
    PRINT 'PersonId column added to FaceTags table.';
END
ELSE
BEGIN
    PRINT 'PersonId column already exists in FaceTags table.';
END

-- 2. Add foreign key constraint for FaceTags.PersonId
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS 
               WHERE CONSTRAINT_NAME = 'FK_FaceTags_Person')
BEGIN
    ALTER TABLE FaceTags 
    ADD CONSTRAINT FK_FaceTags_Person 
    FOREIGN KEY (PersonId) REFERENCES People(Id);
    
    PRINT 'Foreign key constraint FK_FaceTags_Person added.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_FaceTags_Person already exists.';
END

-- 3. Add missing columns to People table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'People' AND COLUMN_NAME = 'TotalTags')
BEGIN
    ALTER TABLE People 
    ADD TotalTags INT NOT NULL DEFAULT 0;
    
    PRINT 'TotalTags column added to People table.';
END
ELSE
BEGIN
    PRINT 'TotalTags column already exists in People table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'People' AND COLUMN_NAME = 'PrimaryThumbnailId')
BEGIN
    ALTER TABLE People 
    ADD PrimaryThumbnailId INT NULL;
    
    PRINT 'PrimaryThumbnailId column added to People table.';
END
ELSE
BEGIN
    PRINT 'PrimaryThumbnailId column already exists in People table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'People' AND COLUMN_NAME = 'LastSeenDate')
BEGIN
    ALTER TABLE People 
    ADD LastSeenDate DATETIME2 NULL;
    
    PRINT 'LastSeenDate column added to People table.';
END
ELSE
BEGIN
    PRINT 'LastSeenDate column already exists in People table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'People' AND COLUMN_NAME = 'RecognitionCount')
BEGIN
    ALTER TABLE People 
    ADD RecognitionCount INT NOT NULL DEFAULT 0;
    
    PRINT 'RecognitionCount column added to People table.';
END
ELSE
BEGIN
    PRINT 'RecognitionCount column already exists in People table.';
END

-- 4. Add missing columns to FaceThumbnails table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceThumbnails' AND COLUMN_NAME = 'PersonId')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD PersonId INT NOT NULL DEFAULT 0;
    
    PRINT 'PersonId column added to FaceThumbnails table.';
END
ELSE
BEGIN
    PRINT 'PersonId column already exists in FaceThumbnails table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceThumbnails' AND COLUMN_NAME = 'FaceTagId')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD FaceTagId INT NOT NULL DEFAULT 0;
    
    PRINT 'FaceTagId column added to FaceThumbnails table.';
END
ELSE
BEGIN
    PRINT 'FaceTagId column already exists in FaceThumbnails table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceThumbnails' AND COLUMN_NAME = 'FaceEncoding')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD FaceEncoding VARBINARY(MAX) NULL;
    
    PRINT 'FaceEncoding column added to FaceThumbnails table.';
END
ELSE
BEGIN
    PRINT 'FaceEncoding column already exists in FaceThumbnails table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceThumbnails' AND COLUMN_NAME = 'Confidence')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD Confidence FLOAT NOT NULL DEFAULT 0.0;
    
    PRINT 'Confidence column added to FaceThumbnails table.';
END
ELSE
BEGIN
    PRINT 'Confidence column already exists in FaceThumbnails table.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceThumbnails' AND COLUMN_NAME = 'IsPrimary')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD IsPrimary BIT NOT NULL DEFAULT 0;
    
    PRINT 'IsPrimary column added to FaceThumbnails table.';
END
ELSE
BEGIN
    PRINT 'IsPrimary column already exists in FaceThumbnails table.';
END

-- 5. Add foreign key constraints for FaceThumbnails
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS 
               WHERE CONSTRAINT_NAME = 'FK_FaceThumbnails_Person')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_Person 
    FOREIGN KEY (PersonId) REFERENCES People(Id);
    
    PRINT 'Foreign key constraint FK_FaceThumbnails_Person added.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_FaceThumbnails_Person already exists.';
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.REFERENTIAL_CONSTRAINTS 
               WHERE CONSTRAINT_NAME = 'FK_FaceThumbnails_FaceTag')
BEGIN
    ALTER TABLE FaceThumbnails 
    ADD CONSTRAINT FK_FaceThumbnails_FaceTag 
    FOREIGN KEY (FaceTagId) REFERENCES FaceTags(Id);
    
    PRINT 'Foreign key constraint FK_FaceThumbnails_FaceTag added.';
END
ELSE
BEGIN
    PRINT 'Foreign key constraint FK_FaceThumbnails_FaceTag already exists.';
END

-- 6. Verify all tables and columns
PRINT '=== Database Schema Verification ===';
PRINT '';

PRINT 'FaceTags table columns:';
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'FaceTags'
ORDER BY ORDINAL_POSITION;

PRINT '';
PRINT 'People table columns:';
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'People'
ORDER BY ORDINAL_POSITION;

PRINT '';
PRINT 'FaceThumbnails table columns:';
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'FaceThumbnails'
ORDER BY ORDINAL_POSITION;

PRINT '';
PRINT 'Database schema update completed successfully!'; 