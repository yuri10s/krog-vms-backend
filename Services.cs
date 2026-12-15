namespace Backend.Services;

using Backend.Models;
using Backend.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

// ================ AUTHENTICATION SERVICE ================

public interface IAuthenticationService
{
    Task<LoginResponse?> AuthenticateAsync(LoginRequest request, Guid clientId);
    string GenerateJwtToken(User user);
    Task<User?> ValidateTokenAsync(string token);
}

public class AuthenticationService : IAuthenticationService
{
    private readonly IDataStore _dataStore;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(IDataStore dataStore, IConfiguration configuration, ILogger<AuthenticationService> logger)
    {
        _dataStore = dataStore;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<LoginResponse?> AuthenticateAsync(LoginRequest request, Guid clientId)
    {
        var user = await _dataStore.GetUserByEmailAsync(request.Email, clientId);
        
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for {Email}", request.Email);
            return null;
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login attempt for inactive user {Email}", request.Email);
            return null;
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _dataStore.UpdateUserAsync(user);

        var token = GenerateJwtToken(user);
        return new LoginResponse
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            ClientId = user.ClientId ?? clientId,
            AccessToken = token
        };
    }

    public string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured")));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim("ClientId", user.ClientId?.ToString() ?? ""),
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<User?> ValidateTokenAsync(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadToken(token) as JwtSecurityToken;
            
            if (jwtToken == null)
                return null;

            var userId = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userId, out var userGuid))
                return null;

            return await _dataStore.GetUserByIdAsync(userGuid);
        }
        catch
        {
            return null;
        }
    }
}

// ================ DASHBOARD SERVICE ================

public interface IDashboardService
{
    Task<DashboardOverviewDto> GetOverviewAsync(Guid clientId);
    Task<AnalyticsDto> GetVisitorAnalyticsAsync(Guid clientId, int days = 30);
    Task<AnalyticsDto> GetBillingAnalyticsAsync(Guid clientId, int months = 12);
    Task<AnalyticsDto> GetOccupancyAnalyticsAsync(Guid clientId, int days = 30);
}

public class DashboardService : IDashboardService
{
    private readonly IDataStore _dataStore;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(IDataStore dataStore, ILogger<DashboardService> logger)
    {
        _dataStore = dataStore;
        _logger = logger;
    }

    public async Task<DashboardOverviewDto> GetOverviewAsync(Guid clientId)
    {
        try
        {
            var overview = new DashboardOverviewDto
            {
                TotalResidents = await _dataStore.GetTotalResidentsAsync(clientId),
                CurrentlyCheckedIn = await _dataStore.GetCurrentlyCheckedInAsync(clientId),
                TodaysVisitors = await _dataStore.GetTodaysVisitorsAsync(clientId),
                PendingInvoices = await _dataStore.GetPendingInvoicesAsync(clientId),
                MonthlyRevenue = await _dataStore.GetMonthlyRevenueAsync(clientId)
            };

            _logger.LogInformation("Dashboard overview retrieved for client {ClientId}", clientId);
            return overview;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving dashboard overview for client {ClientId}", clientId);
            throw;
        }
    }

    public async Task<AnalyticsDto> GetVisitorAnalyticsAsync(Guid clientId, int days = 30)
    {
        try
        {
            var data = await _dataStore.GetVisitorTrendAsync(clientId, days);
            var total = data.Sum(d => d.Value);
            var average = data.Count > 0 ? total / data.Count : 0;
            var percentageChange = CalculatePercentageChange(data);

            return new AnalyticsDto
            {
                Period = "Daily",
                Data = data,
                Total = total,
                Average = average,
                PercentageChange = percentageChange
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving visitor analytics for client {ClientId}", clientId);
            throw;
        }
    }

    public async Task<AnalyticsDto> GetBillingAnalyticsAsync(Guid clientId, int months = 12)
    {
        try
        {
            var data = await _dataStore.GetBillingTrendAsync(clientId, months);
            var total = data.Sum(d => d.Value);
            var average = data.Count > 0 ? total / data.Count : 0;
            var percentageChange = CalculatePercentageChange(data);

            return new AnalyticsDto
            {
                Period = "Monthly",
                Data = data,
                Total = total,
                Average = average,
                PercentageChange = percentageChange
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving billing analytics for client {ClientId}", clientId);
            throw;
        }
    }

    public async Task<AnalyticsDto> GetOccupancyAnalyticsAsync(Guid clientId, int days = 30)
    {
        try
        {
            var data = await _dataStore.GetOccupancyRateAsync(clientId, days);
            var average = data.Count > 0 ? data.Average(d => d.Value) : 0;
            var percentageChange = CalculatePercentageChange(data);

            return new AnalyticsDto
            {
                Period = "Daily",
                Data = data,
                Total = average * data.Count,
                Average = average,
                PercentageChange = percentageChange
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving occupancy analytics for client {ClientId}", clientId);
            throw;
        }
    }

    private decimal CalculatePercentageChange(List<DataPoint> data)
    {
        if (data.Count < 2)
            return 0;

        var oldValue = data.First().Value;
        var newValue = data.Last().Value;

        if (oldValue == 0)
            return newValue > 0 ? 100 : 0;

        return ((newValue - oldValue) / oldValue) * 100;
    }
}

// ================ NOTIFICATION SERVICE ================

public interface INotificationService
{
    Task SendNotificationAsync(Guid clientId, string title, string message, string? data = null);
    Task SendToUserAsync(Guid userId, string title, string message);
}

public class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    public Task SendNotificationAsync(Guid clientId, string title, string message, string? data = null)
    {
        _logger.LogInformation("Notification sent to client {ClientId}: {Title}", clientId, title);
        // TODO: Integrate Firebase Cloud Messaging
        return Task.CompletedTask;
    }

    public Task SendToUserAsync(Guid userId, string title, string message)
    {
        _logger.LogInformation("Notification sent to user {UserId}: {Title}", userId, title);
        // TODO: Integrate Firebase Cloud Messaging
        return Task.CompletedTask;
    }
}

// ================ AUDITING SERVICE ================

public interface IAuditingService
{
    Task LogActionAsync(Guid clientId, Guid userId, string action, string entityType, Guid? entityId = null, string? oldValues = null, string? newValues = null);
}

public class AuditingService : IAuditingService
{
    private readonly IDataStore _dataStore;
    private readonly ILogger<AuditingService> _logger;

    public AuditingService(IDataStore dataStore, ILogger<AuditingService> logger)
    {
        _dataStore = dataStore;
        _logger = logger;
    }

    public async Task LogActionAsync(Guid clientId, Guid userId, string action, string entityType, Guid? entityId = null, string? oldValues = null, string? newValues = null)
    {
        try
        {
            var auditLog = new AuditLog
            {
                ClientId = clientId,
                UserId = userId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                OldValues = oldValues ?? "{}",
                NewValues = newValues ?? "{}"
            };

            await _dataStore.LogAuditAsync(auditLog);
            _logger.LogDebug("Audit logged: {Action} on {EntityType}", action, entityType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging audit action");
        }
    }
}
