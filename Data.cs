namespace Backend.Data;

using Backend.Models;

// ================ INTERFACES ================

public interface IDataStore
{
    Task InitializeAsync();
    
    // Users
    Task<User?> GetUserByEmailAsync(string email, Guid clientId);
    Task<User?> GetUserByIdAsync(Guid userId);
    Task<User> CreateUserAsync(User user);
    Task UpdateUserAsync(User user);
    
    // Residents
    Task<PaginatedResponse<Resident>> GetResidentsAsync(Guid clientId, int page = 1, int pageSize = 20, string? search = null);
    Task<Resident?> GetResidentByIdAsync(Guid id);
    Task<Resident> CreateResidentAsync(Resident resident);
    Task UpdateResidentAsync(Resident resident);
    
    // Visitors
    Task<PaginatedResponse<Visitor>> GetVisitorsAsync(Guid clientId, int page = 1, int pageSize = 20, DateTime? fromDate = null, DateTime? toDate = null);
    Task<Visitor?> GetVisitorByIdAsync(Guid id);
    Task<Visitor> CreateVisitorAsync(Visitor visitor);
    Task UpdateVisitorAsync(Visitor visitor);
    
    // Vendors
    Task<PaginatedResponse<Vendor>> GetVendorsAsync(Guid clientId, int page = 1, int pageSize = 20);
    Task<Vendor?> GetVendorByIdAsync(Guid id);
    Task<Vendor> CreateVendorAsync(Vendor vendor);
    Task UpdateVendorAsync(Vendor vendor);
    
    // Invoices
    Task<PaginatedResponse<Invoice>> GetInvoicesAsync(Guid clientId, int page = 1, int pageSize = 20, string? status = null);
    Task<Invoice?> GetInvoiceByIdAsync(Guid id);
    Task<Invoice> CreateInvoiceAsync(Invoice invoice);
    Task UpdateInvoiceAsync(Invoice invoice);
    
    // Analytics
    Task<int> GetTotalResidentsAsync(Guid clientId);
    Task<int> GetCurrentlyCheckedInAsync(Guid clientId);
    Task<int> GetTodaysVisitorsAsync(Guid clientId);
    Task<int> GetPendingInvoicesAsync(Guid clientId);
    Task<decimal> GetMonthlyRevenueAsync(Guid clientId);
    Task<List<DataPoint>> GetVisitorTrendAsync(Guid clientId, int days = 30);
    Task<List<DataPoint>> GetBillingTrendAsync(Guid clientId, int months = 12);
    Task<List<DataPoint>> GetOccupancyRateAsync(Guid clientId, int days = 30);
    
    // Audit Logs
    Task LogAuditAsync(AuditLog log);
}

// ================ IN-MEMORY IMPLEMENTATION ================

public class InMemoryDataStore : IDataStore
{
    private readonly List<User> _users = new();
    private readonly List<Resident> _residents = new();
    private readonly List<Visitor> _visitors = new();
    private readonly List<Vendor> _vendors = new();
    private readonly List<Invoice> _invoices = new();
    private readonly List<AuditLog> _auditLogs = new();

    public async Task InitializeAsync()
    {
        // Seed test data
        await Task.Run(() =>
        {
            var testClientId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            
            // Create test users
            _users.Add(new User
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000011"),
                Email = "admin@test.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"),
                FullName = "Test Admin",
                PhoneNumber = "+1234567890",
                Role = UserRole.ClientAdmin,
                ClientId = testClientId
            });

            // Create test residents
            for (int i = 1; i <= 50; i++)
            {
                _residents.Add(new Resident
                {
                    Id = Guid.NewGuid(),
                    ClientId = testClientId,
                    FullName = $"Resident {i}",
                    RoomNumber = $"R{i:D3}",
                    PhoneNumber = $"+123456789{i}",
                    Email = $"resident{i}@test.com",
                    CheckInTime = DateTime.UtcNow.AddHours(-i)
                });
            }

            // Create test visitors
            for (int i = 1; i <= 100; i++)
            {
                var checkInTime = DateTime.UtcNow.AddHours(-i);
                _visitors.Add(new Visitor
                {
                    Id = Guid.NewGuid(),
                    ClientId = testClientId,
                    FullName = $"Visitor {i}",
                    PhoneNumber = $"+198765432{i}",
                    Email = $"visitor{i}@test.com",
                    PurposeOfVisit = i % 2 == 0 ? "Medical" : "Family Visit",
                    HostName = $"Resident {i % 50 + 1}",
                    Status = i % 3 == 0 ? VisitStatus.CheckedOut : VisitStatus.CheckedIn,
                    Type = i % 2 == 0 ? VisitorType.PreRegistered : VisitorType.WalkIn,
                    CheckInTime = checkInTime,
                    CheckOutTime = i % 3 == 0 ? checkInTime.AddHours(2) : null
                });
            }

            // Create test vendors
            var vendorCategories = new[] { "Maintenance", "Catering", "Healthcare", "Security", "Transport" };
            for (int i = 0; i < 20; i++)
            {
                _vendors.Add(new Vendor
                {
                    Id = Guid.NewGuid(),
                    ClientId = testClientId,
                    CompanyName = $"Vendor Company {i + 1}",
                    ContactPerson = $"Contact {i + 1}",
                    PhoneNumber = $"+125555555{i}",
                    Email = $"vendor{i}@test.com",
                    ServiceCategory = vendorCategories[i % vendorCategories.Length],
                    IsActive = i % 5 != 0
                });
            }

            // Create test invoices
            for (int i = 1; i <= 50; i++)
            {
                var vendor = _vendors[i % _vendors.Count];
                _invoices.Add(new Invoice
                {
                    Id = Guid.NewGuid(),
                    ClientId = testClientId,
                    VendorId = vendor.Id,
                    InvoiceNumber = $"INV-2024-{i:D5}",
                    InvoiceDate = DateTime.UtcNow.AddDays(-i),
                    Amount = (i * 1000) + (i * 100m),
                    Status = i % 4 switch
                    {
                        0 => "Paid",
                        1 => "Pending",
                        2 => "Approved",
                        _ => "Rejected"
                    },
                    Description = $"Invoice for services on Day {i}"
                });
            }
        });
    }

    // ================ USER METHODS ================

    public Task<User?> GetUserByEmailAsync(string email, Guid clientId)
    {
        return Task.FromResult(_users.FirstOrDefault(u => u.Email == email && u.ClientId == clientId));
    }

    public Task<User?> GetUserByIdAsync(Guid userId)
    {
        return Task.FromResult(_users.FirstOrDefault(u => u.Id == userId));
    }

    public Task<User> CreateUserAsync(User user)
    {
        _users.Add(user);
        return Task.FromResult(user);
    }

    public Task UpdateUserAsync(User user)
    {
        var existing = _users.FirstOrDefault(u => u.Id == user.Id);
        if (existing != null)
        {
            var index = _users.IndexOf(existing);
            _users[index] = user;
        }
        return Task.CompletedTask;
    }

    // ================ RESIDENT METHODS ================

    public Task<PaginatedResponse<Resident>> GetResidentsAsync(Guid clientId, int page = 1, int pageSize = 20, string? search = null)
    {
        var query = _residents.Where(r => r.ClientId == clientId);

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(r => r.FullName.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        var totalCount = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult(new PaginatedResponse<Resident>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public Task<Resident?> GetResidentByIdAsync(Guid id)
    {
        return Task.FromResult(_residents.FirstOrDefault(r => r.Id == id));
    }

    public Task<Resident> CreateResidentAsync(Resident resident)
    {
        _residents.Add(resident);
        return Task.FromResult(resident);
    }

    public Task UpdateResidentAsync(Resident resident)
    {
        var existing = _residents.FirstOrDefault(r => r.Id == resident.Id);
        if (existing != null)
        {
            var index = _residents.IndexOf(existing);
            _residents[index] = resident;
        }
        return Task.CompletedTask;
    }

    // ================ VISITOR METHODS ================

    public Task<PaginatedResponse<Visitor>> GetVisitorsAsync(Guid clientId, int page = 1, int pageSize = 20, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var query = _visitors.Where(v => v.ClientId == clientId);

        if (fromDate.HasValue)
            query = query.Where(v => v.CheckInTime >= fromDate.Value);
        
        if (toDate.HasValue)
            query = query.Where(v => v.CheckInTime <= toDate.Value);

        var totalCount = query.Count();
        var items = query.OrderByDescending(v => v.CheckInTime).Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult(new PaginatedResponse<Visitor>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public Task<Visitor?> GetVisitorByIdAsync(Guid id)
    {
        return Task.FromResult(_visitors.FirstOrDefault(v => v.Id == id));
    }

    public Task<Visitor> CreateVisitorAsync(Visitor visitor)
    {
        _visitors.Add(visitor);
        return Task.FromResult(visitor);
    }

    public Task UpdateVisitorAsync(Visitor visitor)
    {
        var existing = _visitors.FirstOrDefault(v => v.Id == visitor.Id);
        if (existing != null)
        {
            var index = _visitors.IndexOf(existing);
            _visitors[index] = visitor;
        }
        return Task.CompletedTask;
    }

    // ================ VENDOR METHODS ================

    public Task<PaginatedResponse<Vendor>> GetVendorsAsync(Guid clientId, int page = 1, int pageSize = 20)
    {
        var query = _vendors.Where(v => v.ClientId == clientId);
        var totalCount = query.Count();
        var items = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult(new PaginatedResponse<Vendor>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public Task<Vendor?> GetVendorByIdAsync(Guid id)
    {
        return Task.FromResult(_vendors.FirstOrDefault(v => v.Id == id));
    }

    public Task<Vendor> CreateVendorAsync(Vendor vendor)
    {
        _vendors.Add(vendor);
        return Task.FromResult(vendor);
    }

    public Task UpdateVendorAsync(Vendor vendor)
    {
        var existing = _vendors.FirstOrDefault(v => v.Id == vendor.Id);
        if (existing != null)
        {
            var index = _vendors.IndexOf(existing);
            _vendors[index] = vendor;
        }
        return Task.CompletedTask;
    }

    // ================ INVOICE METHODS ================

    public Task<PaginatedResponse<Invoice>> GetInvoicesAsync(Guid clientId, int page = 1, int pageSize = 20, string? status = null)
    {
        var query = _invoices.Where(i => i.ClientId == clientId);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(i => i.Status == status);

        var totalCount = query.Count();
        var items = query.OrderByDescending(i => i.InvoiceDate).Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Task.FromResult(new PaginatedResponse<Invoice>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public Task<Invoice?> GetInvoiceByIdAsync(Guid id)
    {
        return Task.FromResult(_invoices.FirstOrDefault(i => i.Id == id));
    }

    public Task<Invoice> CreateInvoiceAsync(Invoice invoice)
    {
        _invoices.Add(invoice);
        return Task.FromResult(invoice);
    }

    public Task UpdateInvoiceAsync(Invoice invoice)
    {
        var existing = _invoices.FirstOrDefault(i => i.Id == invoice.Id);
        if (existing != null)
        {
            var index = _invoices.IndexOf(existing);
            _invoices[index] = invoice;
        }
        return Task.CompletedTask;
    }

    // ================ ANALYTICS METHODS ================

    public Task<int> GetTotalResidentsAsync(Guid clientId)
    {
        return Task.FromResult(_residents.Count(r => r.ClientId == clientId));
    }

    public Task<int> GetCurrentlyCheckedInAsync(Guid clientId)
    {
        return Task.FromResult(_visitors.Count(v => v.ClientId == clientId && v.Status == VisitStatus.CheckedIn));
    }

    public Task<int> GetTodaysVisitorsAsync(Guid clientId)
    {
        var today = DateTime.UtcNow.Date;
        return Task.FromResult(_visitors.Count(v => v.ClientId == clientId && v.CheckInTime.Date == today));
    }

    public Task<int> GetPendingInvoicesAsync(Guid clientId)
    {
        return Task.FromResult(_invoices.Count(i => i.ClientId == clientId && i.Status == "Pending"));
    }

    public Task<decimal> GetMonthlyRevenueAsync(Guid clientId)
    {
        var thisMonth = DateTime.UtcNow.AddMonths(-1);
        return Task.FromResult(_invoices
            .Where(i => i.ClientId == clientId && i.InvoiceDate >= thisMonth && i.Status == "Paid")
            .Sum(i => i.Amount));
    }

    public Task<List<DataPoint>> GetVisitorTrendAsync(Guid clientId, int days = 30)
    {
        var data = new List<DataPoint>();
        for (int i = 0; i < days; i++)
        {
            var date = DateTime.UtcNow.AddDays(-i).Date;
            var count = _visitors.Count(v => v.ClientId == clientId && v.CheckInTime.Date == date);
            data.Add(new DataPoint { Label = date.ToString("yyyy-MM-dd"), Value = count, Date = date });
        }
        return Task.FromResult(data.OrderBy(d => d.Date).ToList());
    }

    public Task<List<DataPoint>> GetBillingTrendAsync(Guid clientId, int months = 12)
    {
        var data = new List<DataPoint>();
        for (int i = 0; i < months; i++)
        {
            var month = DateTime.UtcNow.AddMonths(-i);
            var amount = _invoices
                .Where(inv => inv.ClientId == clientId && inv.InvoiceDate.Year == month.Year && inv.InvoiceDate.Month == month.Month)
                .Sum(inv => inv.Amount);
            data.Add(new DataPoint { Label = month.ToString("yyyy-MM"), Value = amount, Date = month });
        }
        return Task.FromResult(data.OrderBy(d => d.Date).ToList());
    }

    public Task<List<DataPoint>> GetOccupancyRateAsync(Guid clientId, int days = 30)
    {
        var data = new List<DataPoint>();
        var totalBeds = Math.Max(_residents.Count(r => r.ClientId == clientId), 1);
        for (int i = 0; i < days; i++)
        {
            var date = DateTime.UtcNow.AddDays(-i).Date;
            var occupied = _residents.Count(r => r.ClientId == clientId && r.CheckInTime.Date <= date);
            var occupancyRate = (occupied * 100m) / totalBeds;
            data.Add(new DataPoint { Label = date.ToString("yyyy-MM-dd"), Value = occupancyRate, Date = date });
        }
        return Task.FromResult(data.OrderBy(d => d.Date).ToList());
    }

    // ================ AUDIT METHODS ================

    public Task LogAuditAsync(AuditLog log)
    {
        _auditLogs.Add(log);
        return Task.CompletedTask;
    }
}
