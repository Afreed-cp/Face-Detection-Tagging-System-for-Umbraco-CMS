-- Add PersonId column to FaceTags table
-- Run this script in SQL Server Management Studio or your database tool

-- Check if the column already exists
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'FaceTags' AND COLUMN_NAME = 'PersonId')
BEGIN
    -- Add the PersonId column
    ALTER TABLE FaceTags 
    ADD PersonId INT NULL;
    
    -- Add foreign key constraint
    ALTER TABLE FaceTags 
    ADD CONSTRAINT FK_FaceTags_Person 
    FOREIGN KEY (PersonId) REFERENCES People(Id);
    
    PRINT 'PersonId column added to FaceTags table successfully.';
END
ELSE
BEGIN
    PRINT 'PersonId column already exists in FaceTags table.';
END

-- Verify the column was added
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'FaceTags' AND COLUMN_NAME = 'PersonId'; 