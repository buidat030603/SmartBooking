namespace SmartBooking.Domain.Entities;

public class User
{
    // Dùng Guid thay vì int để tránh lộ/đoán ID người dùng tuần tự trên URL.
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Role Role { get; set; } = null!;
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Branch> ManagedBranches { get; set; } = new List<Branch>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
