namespace SmartBooking.Domain.Entities;

public class Branch
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    // Nullable để có thể tạo chi nhánh trước khi gán BranchManager (phân quyền chống IDOR ở Task 10-12).
    public Guid? ManagerId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? Manager { get; set; }
    public ICollection<Court> Courts { get; set; } = new List<Court>();
}
