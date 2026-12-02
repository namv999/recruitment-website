/*
    Add soft-delete flags for job categories, skill categories and skills.
    Existing rows are backfilled as active. Safe to run more than once.
    After running this script, use "Update Model from Database" for these
    three tables in DAL/RecruitmentModel.edmx; do not edit generated EDMX files manually.
*/

IF COL_LENGTH(N'dbo.job_categories', N'is_active') IS NULL
BEGIN
    ALTER TABLE dbo.job_categories
        ADD is_active BIT NOT NULL
            CONSTRAINT DF_job_categories_is_active DEFAULT (1) WITH VALUES;
END;
GO

IF COL_LENGTH(N'dbo.skill_categories', N'is_active') IS NULL
BEGIN
    ALTER TABLE dbo.skill_categories
        ADD is_active BIT NOT NULL
            CONSTRAINT DF_skill_categories_is_active DEFAULT (1) WITH VALUES;
END;
GO

IF COL_LENGTH(N'dbo.skills', N'is_active') IS NULL
BEGIN
    ALTER TABLE dbo.skills
        ADD is_active BIT NOT NULL
            CONSTRAINT DF_skills_is_active DEFAULT (1) WITH VALUES;
END;
GO
