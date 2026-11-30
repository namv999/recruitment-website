/* Demo accounts only. Replace {HASH_123456} with a BCrypt hash before running. */
USE recruitment_db;
SET XACT_ABORT ON;

DECLARE @PasswordHash NVARCHAR(255) = N'$2a$12$X9Gw5YlacCwUryfa2LwV0unIJcqjDf6cpRUK02AELW/HmmwJaX9/G';
IF @PasswordHash = N'{HASH_123456}'
    THROW 50001, 'Replace {HASH_123456} with a BCrypt hash generated from the demo password.', 1;

BEGIN TRANSACTION;

DECLARE @Accounts TABLE
(
    email NVARCHAR(255) NOT NULL PRIMARY KEY,
    role VARCHAR(20) NOT NULL
);

INSERT INTO @Accounts (email, role) VALUES
    (N'employer1@fpt-example.com', 'employer'),
    (N'candidate1@gmail-example.com', 'candidate'),
    (N'admin@recruitment-example.com', 'admin');

UPDATE u
SET u.password_hash = @PasswordHash,
    u.role = a.role,
    u.status = 'active',
    u.updated_at = SYSDATETIME()
FROM dbo.users AS u
INNER JOIN @Accounts AS a ON a.email = u.email;

INSERT INTO dbo.users (email, password_hash, role, status, created_at, updated_at)
SELECT a.email, @PasswordHash, a.role, 'active', SYSDATETIME(), SYSDATETIME()
FROM @Accounts AS a
WHERE NOT EXISTS (SELECT 1 FROM dbo.users AS u WHERE u.email = a.email);

COMMIT TRANSACTION;
