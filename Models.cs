namespace Backend.Models;

// ================ ENUMS ================

public enum UserRole
{
    SystemAdmin,
    SchoolAdmin,
    ClientAdmin,
    Guard,
    Teacher,
    Parent
}

public enum VisitStatus
{
    CheckedIn,
    CheckedOut,
    NoShow
}

public enum VisitorType
{
    PreRegistered,
    WalkIn
}

// ================ DOMAIN MODELS ================

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public UserRole Role { get; set; }
    public Guid? ClientId { get; set; }  // Tenant ID for multi-tenancy
    public bool IsActive { get; set; } = true;
    public bool TwoFactorEnabled { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
}

public class Resident
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }  // Which school/facility
    public string FullName { get; set; } = null!;
    public string RoomNumber { get; set; } = null!;
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Visitor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }  // Which school/facility
    public string FullName { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string? Email { get; set; }
    public string? VehicleLicensePlate { get; set; }
    public string PurposeOfVisit { get; set; } = null!;
    public string HostName { get; set; } = null!;
    public VisitStatus Status { get; set; } = VisitStatus.CheckedIn;
    public VisitorType Type { get; set; }
    public DateTime CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Vendor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }  // Which school/facility
    public string CompanyName { get; set; } = null!;
    public string ContactPerson { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string ServiceCategory { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }  // Which school/facility
    public Guid VendorId { get; set; }
    public string InvoiceNumber { get; set; } = null!;
    public DateTime InvoiceDate { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Pending";  // Pending, Approved, Paid, Rejected
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }  // Tenant
    public Guid UserId { get; set; }
    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public Guid? EntityId { get; set; }
    public string OldValues { get; set; } = "{}";
    public string NewValues { get; set; } = "{}";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ================ DTOs ================

// Authentication DTOs
public class LoginRequest
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class LoginResponse
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public UserRole Role { get; set; }
    public Guid ClientId { get; set; }
    public string AccessToken { get; set; } = null!;
    public int ExpiresIn { get; set; } = 3600;
}

// Dashboard DTOs
public class DashboardOverviewDto
{
    public int TotalResidents { get; set; }
    public int CurrentlyCheckedIn { get; set; }
    public int TodaysVisitors { get; set; }
    public int PendingInvoices { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class AnalyticsDto
{
    public string Period { get; set; } = null!;  // Daily, Weekly, Monthly
    public List<DataPoint> Data { get; set; } = new();
    public decimal Total { get; set; }
    public decimal Average { get; set; }
    public decimal PercentageChange { get; set; }
}

public class DataPoint
{
    public string Label { get; set; } = null!;
    public decimal Value { get; set; }
    public DateTime Date { get; set; }
}

public class PaginatedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalCount { get; set; }
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

public class ErrorResponse
{
    public string Code { get; set; } = "ERROR";
    public string Message { get; set; } = null!;
    public Dictionary<string, string[]>? Errors { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
