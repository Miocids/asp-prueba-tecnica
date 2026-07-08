using Dapper;
using Microsoft.Data.SqlClient;
using PruebaTecnica.Models;

namespace PruebaTecnica.Services
{
    public class UserService
    {
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 30;

        private readonly string _connectionString;

        public UserService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        /// <summary>
        /// Returns the user by username to check lockout BEFORE verifying password.
        /// </summary>
        public async Task<UserModel?> GetByUsernameAsync(string username)
        {
            const string sql = @"
                SELECT Id, Username, Email, PasswordHash, FullName, Role,
                       IsActive, FailedLoginAttempts, LockoutEnd, CreatedAt,
                       FirstName, LastName, SecondLastName, DocType, DocNumber,
                       BirthDate, Nationality, Gender, SecEmail, MobilePhone,
                       SecPhoneType, SecPhone, HireType, HireDate, JobTitle, Department
                FROM Users
                WHERE Username = @Username";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QueryFirstOrDefaultAsync<UserModel>(sql, new { Username = username });
        }

        /// <summary>
        /// Validates credentials. Returns the user on success, null on failure.
        /// Increments CVF on wrong password and locks after MaxFailedAttempts.
        /// </summary>
        public async Task<(UserModel? User, string? Error)> ValidateUserAsync(string username, string password)
        {
            var user = await GetByUsernameAsync(username);

            if (user == null || !user.IsActive)
                return (null, "Usuario o contraseña incorrectos.");

            // Check lockout
            if (user.IsLockedOut)
            {
                var mins = (int)Math.Ceiling(user.RemainingLockout!.Value.TotalMinutes);
                return (null, $"Su cuenta está bloqueada temporalmente. Intente nuevamente en {mins} minuto(s).");
            }

            // Verify password
            bool valid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);

            if (!valid)
            {
                await RegisterFailedAttemptAsync(user);

                // Reload after increment
                user = await GetByUsernameAsync(username);
                int remaining = MaxFailedAttempts - (user?.FailedLoginAttempts ?? MaxFailedAttempts);

                if (user?.IsLockedOut == true)
                    return (null, $"Ha alcanzado el máximo de intentos fallidos. Su cuenta ha sido bloqueada por {LockoutMinutes} minutos.");

                if (remaining > 0)
                    return (null, $"Usuario o contraseña incorrectos. Le quedan {remaining} intento(s) antes del bloqueo.");

                return (null, "Usuario o contraseña incorrectos.");
            }

            // Successful login — reset CVF
            await ResetFailedAttemptsAsync(user.Id);
            user.FailedLoginAttempts = 0;
            user.LockoutEnd = null;

            return (user, null);
        }

        public async Task<IEnumerable<UserModel>> GetAllUsersAsync()
        {
            const string sql = @"
                SELECT Id, Username, Email, FullName, Role, IsActive,
                       FailedLoginAttempts, LockoutEnd, CreatedAt,
                       FirstName, LastName, SecondLastName, DocType, DocNumber,
                       BirthDate, Nationality, Gender, SecEmail, MobilePhone,
                       SecPhoneType, SecPhone, HireType, HireDate, JobTitle, Department
                FROM Users
                ORDER BY CreatedAt DESC";

            using var conn = new SqlConnection(_connectionString);
            return await conn.QueryAsync<UserModel>(sql);
        }

        private async Task RegisterFailedAttemptAsync(UserModel user)
        {
            using var conn = new SqlConnection(_connectionString);
            int newCount = user.FailedLoginAttempts + 1;

            if (newCount >= MaxFailedAttempts)
            {
                var lockUntil = DateTime.UtcNow.AddMinutes(LockoutMinutes);
                await conn.ExecuteAsync(@"
                    UPDATE Users
                    SET FailedLoginAttempts = @Count, LockoutEnd = @LockUntil
                    WHERE Id = @Id",
                    new { Count = newCount, LockUntil = lockUntil, user.Id });
            }
            else
            {
                await conn.ExecuteAsync(@"
                    UPDATE Users
                    SET FailedLoginAttempts = @Count
                    WHERE Id = @Id",
                    new { Count = newCount, user.Id });
            }
        }

        private async Task ResetFailedAttemptsAsync(int userId)
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.ExecuteAsync(@"
                UPDATE Users
                SET FailedLoginAttempts = 0, LockoutEnd = NULL
                WHERE Id = @Id",
                new { Id = userId });
        }

        public async Task<(bool Success, string Error)> CreateUserAsync(UserModel user, string password)
        {
            using var conn = new SqlConnection(_connectionString);

            // Check for duplicate username
            var existingUser = await conn.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(1) FROM Users WHERE Username = @Username", new { user.Username });
            
            if (existingUser > 0)
                return (false, "El nombre de usuario ya está en uso.");

            // Check for duplicate email
            var existingEmail = await conn.QueryFirstOrDefaultAsync<int>(
                "SELECT COUNT(1) FROM Users WHERE Email = @Email", new { user.Email });
            
            if (existingEmail > 0)
                return (false, "El correo electrónico ya está en uso.");

            // Hash password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password, 11);

            const string sql = @"
                INSERT INTO Users (Username, Email, PasswordHash, FullName, Role, IsActive, CreatedAt, FailedLoginAttempts)
                VALUES (@Username, @Email, @PasswordHash, @FullName, @Role, @IsActive, @CreatedAt, 0)";

            await conn.ExecuteAsync(sql, new
            {
                user.Username,
                user.Email,
                PasswordHash = passwordHash,
                user.FullName,
                user.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });

            return (true, string.Empty);
        }

        public async Task<bool> UpdateUserProfileAsync(UserModel model)
        {
            const string sql = @"
                UPDATE Users
                SET FirstName = @FirstName,
                    LastName = @LastName,
                    SecondLastName = @SecondLastName,
                    DocType = @DocType,
                    DocNumber = @DocNumber,
                    BirthDate = @BirthDate,
                    Nationality = @Nationality,
                    Gender = @Gender,
                    Email = @Email,
                    SecEmail = @SecEmail,
                    MobilePhone = @MobilePhone,
                    SecPhoneType = @SecPhoneType,
                    SecPhone = @SecPhone,
                    HireType = @HireType,
                    HireDate = @HireDate
                WHERE Username = @Username";

            using var conn = new SqlConnection(_connectionString);
            var result = await conn.ExecuteAsync(sql, new
            {
                model.FirstName,
                model.LastName,
                model.SecondLastName,
                model.DocType,
                model.DocNumber,
                model.BirthDate,
                model.Nationality,
                model.Gender,
                model.Email,
                model.SecEmail,
                model.MobilePhone,
                model.SecPhoneType,
                model.SecPhone,
                model.HireType,
                model.HireDate,
                model.Username
            });

            return result > 0;
        }
    }
}
