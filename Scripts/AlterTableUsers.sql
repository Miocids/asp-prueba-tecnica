-- ============================================================
-- Prueba Técnica ASP.NET Core - Modificación de la tabla Users
-- Añade los campos necesarios para el Perfil de Usuario
-- ============================================================

USE db_prueba;
GO

-- 1. Añadir nuevas columnas a la tabla Users
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'FirstName')
BEGIN
    ALTER TABLE Users ADD 
        FirstName NVARCHAR(100) NULL,
        LastName NVARCHAR(100) NULL,
        SecondLastName NVARCHAR(100) NULL,
        DocType NVARCHAR(20) NULL,
        DocNumber NVARCHAR(20) NULL,
        BirthDate DATE NULL,
        Nationality NVARCHAR(50) NULL,
        Gender NVARCHAR(20) NULL,
        SecEmail NVARCHAR(150) NULL,
        MobilePhone NVARCHAR(20) NULL,
        SecPhoneType NVARCHAR(20) NULL,
        SecPhone NVARCHAR(20) NULL,
        HireType NVARCHAR(50) NULL,
        HireDate DATE NULL,
        JobTitle NVARCHAR(100) NULL,
        Department NVARCHAR(100) NULL;
END
GO

-- 2. Actualizar el usuario de prueba con los datos del mockup
UPDATE Users
SET 
    FirstName = 'July Camila',
    LastName = 'Mendoza',
    SecondLastName = 'Quispe',
    DocType = 'DNI',
    DocNumber = '07079879',
    BirthDate = '1944-04-15',
    Nationality = 'Peruana',
    Gender = 'Femenino',
    MobilePhone = '+51 999 999 999',
    HireType = 'CAS',
    HireDate = '2015-03-09',
    JobTitle = 'Administrador de Recursos',
    Department = '011 Ministerio de Salud'
WHERE Username = 'usuario';
GO

SELECT * FROM Users WHERE Username = 'usuario';
GO
