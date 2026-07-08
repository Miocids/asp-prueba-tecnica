-- ============================================================
-- Prueba Técnica ASP.NET Core - Script de base de datos
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'db_prueba')
BEGIN
    CREATE DATABASE db_prueba;
END
GO

USE db_prueba;
GO

-- Tabla de usuarios
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        Id           INT IDENTITY(1,1) PRIMARY KEY,
        Username     NVARCHAR(100)  NOT NULL UNIQUE,
        Email        NVARCHAR(150)  NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256)  NOT NULL,
        FullName     NVARCHAR(200)  NULL,
        Role         NVARCHAR(50)   NOT NULL DEFAULT 'User',
        IsActive     BIT            NOT NULL DEFAULT 1,
        CreatedAt    DATETIME       NOT NULL DEFAULT GETDATE()
    );
END
GO

-- ============================================================
-- Usuarios de prueba
-- Contraseña de admin: Admin123!
-- Hash generado con BCrypt work factor 11
-- ============================================================
IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = 'admin')
BEGIN
    INSERT INTO Users (Username, Email, PasswordHash, FullName, Role)
    VALUES (
        'admin',
        'admin@prueba.com',
        '$2a$11$K7PaHkPX5g0cNu7CAvNDMuN.MlGQmWWqMAnmXDPeRmLCHuVFZTxDq',
        'Administrador del Sistema',
        'Admin'
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM Users WHERE Username = 'usuario')
BEGIN
    INSERT INTO Users (Username, Email, PasswordHash, FullName, Role)
    VALUES (
        'usuario',
        'usuario@prueba.com',
        '$2a$11$9FAphrL1OFtBSY8Rd9UJ3u5Mc8CuFT9VkWLq6cHGm5rCEY/RwS1WS',
        'Usuario de Prueba',
        'User'
    );
END
GO

-- Consulta de verificación
SELECT Id, Username, Email, FullName, Role, IsActive, CreatedAt
FROM Users;
GO
