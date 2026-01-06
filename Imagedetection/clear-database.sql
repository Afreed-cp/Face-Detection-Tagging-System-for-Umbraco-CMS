-- Clear all face detection related tables
-- Run this in SQL Server Management Studio or your database tool

-- Clear tables in the correct order (respecting foreign key constraints)
DELETE FROM FaceThumbnails;
DELETE FROM FaceTags;
DELETE FROM FaceDetections;
DELETE FROM People;

-- Reset identity columns (auto-increment)
DBCC CHECKIDENT ('FaceThumbnails', RESEED, 0);
DBCC CHECKIDENT ('FaceTags', RESEED, 0);
DBCC CHECKIDENT ('FaceDetections', RESEED, 0);
DBCC CHECKIDENT ('People', RESEED, 0);

-- Verify tables are empty
SELECT 'FaceThumbnails' as TableName, COUNT(*) as RowCount FROM FaceThumbnails
UNION ALL
SELECT 'FaceTags', COUNT(*) FROM FaceTags
UNION ALL
SELECT 'FaceDetections', COUNT(*) FROM FaceDetections
UNION ALL
SELECT 'People', COUNT(*) FROM People; 