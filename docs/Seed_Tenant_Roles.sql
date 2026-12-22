-- Cap quyen cho role Lecturer/Student cua tenant Default (TenantId = 1)
USE TOEICDb;
DECLARE @lec BIGINT = (SELECT Id FROM AbpRoles WHERE TenantId=1 AND Name='Lecturer');
DECLARE @stu BIGINT = (SELECT Id FROM AbpRoles WHERE TenantId=1 AND Name='Student');
INSERT INTO AbpPermissions (Discriminator,Name,IsGranted,CreationTime,TenantId,RoleId)
SELECT 'RolePermissionSetting', v.n, 1, GETUTCDATE(), 1, @lec
FROM (VALUES ('Pages.Exams'),('Pages.Exams.Import'),('Pages.Exams.Edit'),('Pages.Exams.Publish'),('Pages.Exams.Statistics')) v(n)
WHERE NOT EXISTS (SELECT 1 FROM AbpPermissions p WHERE p.RoleId=@lec AND p.Name=v.n);
INSERT INTO AbpPermissions (Discriminator,Name,IsGranted,CreationTime,TenantId,RoleId)
SELECT 'RolePermissionSetting','Pages.Student.Exam',1,GETUTCDATE(),1,@stu
WHERE NOT EXISTS (SELECT 1 FROM AbpPermissions p WHERE p.RoleId=@stu AND p.Name='Pages.Student.Exam');
