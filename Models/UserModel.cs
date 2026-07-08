namespace PruebaTecnica.Models
{
    public class UserModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public string Role { get; set; } = "User";
        public bool IsActive { get; set; } = true;
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LockoutEnd { get; set; }
        
        // Perfil de Usuario
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? SecondLastName { get; set; }
        public string? DocType { get; set; }
        public string? DocNumber { get; set; }
        public DateTime? BirthDate { get; set; }
        public string? Nationality { get; set; }
        public string? Gender { get; set; }
        public string? SecEmail { get; set; }
        public string? MobilePhone { get; set; }
        public string? SecPhoneType { get; set; }
        public string? SecPhone { get; set; }
        public string? HireType { get; set; }
        public DateTime? HireDate { get; set; }
        public string? JobTitle { get; set; }
        public string? Department { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsLockedOut =>
            LockoutEnd.HasValue && LockoutEnd.Value > DateTime.UtcNow;

        public TimeSpan? RemainingLockout =>
            IsLockedOut ? LockoutEnd!.Value - DateTime.UtcNow : null;
    }
}
