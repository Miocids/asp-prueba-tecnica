using Dapper;
using Microsoft.Data.SqlClient;

namespace PruebaTecnica.Services
{
    public static class DatabaseInitializer
    {
        public static void Initialize(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            var masterConnStr = connectionString
                .Replace("Database=db_prueba", "Database=master", StringComparison.OrdinalIgnoreCase)
                .Replace("Initial Catalog=db_prueba", "Initial Catalog=master", StringComparison.OrdinalIgnoreCase);

            // Retry connection loop for Docker boot
            int retries = 10;
            while (retries > 0)
            {
                try
                {
                    using (var masterConn = new SqlConnection(masterConnStr))
                    {
                        masterConn.Open();
                        var dbExists = masterConn.ExecuteScalar<int>(
                            "SELECT COUNT(1) FROM sys.databases WHERE name = 'db_prueba'");

                        if (dbExists == 0)
                            masterConn.Execute("CREATE DATABASE db_prueba");
                    }
                    break; // Success!
                }
                catch (SqlException)
                {
                    retries--;
                    if (retries == 0) throw;
                    Thread.Sleep(5000); // Wait 5 seconds before retrying
                }
            }

            using var conn = new SqlConnection(connectionString);
            conn.Open();

            // Create table
            conn.Execute(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
                BEGIN
                    CREATE TABLE Users (
                        Id                  INT IDENTITY(1,1) PRIMARY KEY,
                        Username            NVARCHAR(100) NOT NULL UNIQUE,
                        Email               NVARCHAR(150) NOT NULL UNIQUE,
                        PasswordHash        NVARCHAR(256) NOT NULL,
                        FullName            NVARCHAR(200) NULL,
                        Role                NVARCHAR(50)  NOT NULL DEFAULT 'User',
                        IsActive            BIT           NOT NULL DEFAULT 1,
                        FailedLoginAttempts INT           NOT NULL DEFAULT 0,
                        LockoutEnd          DATETIME      NULL,
                        CreatedAt           DATETIME      NOT NULL DEFAULT GETDATE(),
                        FirstName           NVARCHAR(100) NULL,
                        LastName            NVARCHAR(100) NULL,
                        SecondLastName      NVARCHAR(100) NULL,
                        DocType             NVARCHAR(20)  NULL,
                        DocNumber           NVARCHAR(20)  NULL,
                        BirthDate           DATE          NULL,
                        Nationality         NVARCHAR(50)  NULL,
                        Gender              NVARCHAR(20)  NULL,
                        SecEmail            NVARCHAR(150) NULL,
                        MobilePhone         NVARCHAR(20)  NULL,
                        SecPhoneType        NVARCHAR(20)  NULL,
                        SecPhone            NVARCHAR(20)  NULL,
                        HireType            NVARCHAR(50)  NULL,
                        HireDate            DATE          NULL,
                        JobTitle            NVARCHAR(100) NULL,
                        Department          NVARCHAR(100) NULL
                    )
                END");

            // Add CVF columns and Profile columns if upgrading from older schema
            conn.Execute(@"
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'FailedLoginAttempts')
                    ALTER TABLE Users ADD FailedLoginAttempts INT NOT NULL DEFAULT 0;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'LockoutEnd')
                    ALTER TABLE Users ADD LockoutEnd DATETIME NULL;
                
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'FirstName')
                    ALTER TABLE Users ADD FirstName NVARCHAR(100) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'LastName')
                    ALTER TABLE Users ADD LastName NVARCHAR(100) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'SecondLastName')
                    ALTER TABLE Users ADD SecondLastName NVARCHAR(100) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'DocType')
                    ALTER TABLE Users ADD DocType NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'DocNumber')
                    ALTER TABLE Users ADD DocNumber NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'BirthDate')
                    ALTER TABLE Users ADD BirthDate DATE NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Nationality')
                    ALTER TABLE Users ADD Nationality NVARCHAR(50) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Gender')
                    ALTER TABLE Users ADD Gender NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'SecEmail')
                    ALTER TABLE Users ADD SecEmail NVARCHAR(150) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'MobilePhone')
                    ALTER TABLE Users ADD MobilePhone NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'SecPhoneType')
                    ALTER TABLE Users ADD SecPhoneType NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'SecPhone')
                    ALTER TABLE Users ADD SecPhone NVARCHAR(20) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'HireType')
                    ALTER TABLE Users ADD HireType NVARCHAR(50) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'HireDate')
                    ALTER TABLE Users ADD HireDate DATE NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'JobTitle')
                    ALTER TABLE Users ADD JobTitle NVARCHAR(100) NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('Users') AND name = 'Department')
                    ALTER TABLE Users ADD Department NVARCHAR(100) NULL;");

            // Seed admin (password: Admin123!)
            var adminExists = conn.ExecuteScalar<int>("SELECT COUNT(1) FROM Users WHERE Username = 'admin'");
            if (adminExists == 0)
            {
                conn.Execute(@"
                    INSERT INTO Users (Username, Email, PasswordHash, FullName, Role)
                    VALUES (@Username, @Email, @PasswordHash, @FullName, @Role)",
                    new
                    {
                        Username = "admin",
                        Email = "admin@prueba.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                        FullName = "Administrador del Sistema",
                        Role = "Admin"
                    });
            }

            // Seed standard user (password: Admin123! to match user expectation)
            var userExists = conn.ExecuteScalar<int>("SELECT COUNT(1) FROM Users WHERE Username = 'usuario'");
            if (userExists == 0)
            {
                conn.Execute(@"
                    INSERT INTO Users (Username, Email, PasswordHash, FullName, Role, FirstName, LastName, SecondLastName, DocType, DocNumber, BirthDate, Nationality, Gender, MobilePhone, HireType, HireDate, JobTitle, Department)
                    VALUES (@Username, @Email, @PasswordHash, @FullName, @Role, @FirstName, @LastName, @SecondLastName, @DocType, @DocNumber, @BirthDate, @Nationality, @Gender, @MobilePhone, @HireType, @HireDate, @JobTitle, @Department)",
                    new
                    {
                        Username = "usuario",
                        Email = "usuario@prueba.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                        FullName = "Mendoza Quispe, July Camila",
                        Role = "User",
                        FirstName = "July Camila",
                        LastName = "Mendoza",
                        SecondLastName = "Quispe",
                        DocType = "DNI",
                        DocNumber = "07079879",
                        BirthDate = new DateTime(1944, 4, 15),
                        Nationality = "Peruana",
                        Gender = "Femenino",
                        MobilePhone = "+51 999 999 999",
                        HireType = "CAS",
                        HireDate = new DateTime(2015, 3, 9),
                        JobTitle = "Administrador de Recursos",
                        Department = "011 Ministerio de Salud"
                    });
            }
        }
    }
}
