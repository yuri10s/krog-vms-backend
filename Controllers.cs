namespace Backend.Controllers;

using Backend.Models;
using Backend.Services;
using Backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IDataStore _dataStore;
    private readonly ILogger<DashboardController> _logger;

    private Guid ClientId => new(User.FindFirst("ClientId")?.Value ?? "00000000-0000-0000-0000-000000000001");

    public DashboardController(IDashboardService dashboardService, IDataStore dataStore, ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _dataStore = dataStore;
        _logger = logger;
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(DashboardOverviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DashboardOverviewDto>> GetOverview()
    {
        try
        {
            var overview = await _dashboardService.GetOverviewAsync(ClientId);
            return Ok(overview);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetOverview");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("analytics/visitors")]
    [ProducesResponseType(typeof(AnalyticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyticsDto>> GetVisitorAnalytics([FromQuery] int days = 30)
    {
        try
        {
            if (days <= 0 || days > 365)
                return BadRequest(new ErrorResponse { Code = "INVALID_DAYS", Message = "Days must be between 1 and 365" });

            var analytics = await _dashboardService.GetVisitorAnalyticsAsync(ClientId, days);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetVisitorAnalytics");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("analytics/billing")]
    [ProducesResponseType(typeof(AnalyticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyticsDto>> GetBillingAnalytics([FromQuery] int months = 12)
    {
        try
        {
            if (months <= 0 || months > 60)
                return BadRequest(new ErrorResponse { Code = "INVALID_MONTHS", Message = "Months must be between 1 and 60" });

            var analytics = await _dashboardService.GetBillingAnalyticsAsync(ClientId, months);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetBillingAnalytics");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("analytics/occupancy")]
    [ProducesResponseType(typeof(AnalyticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyticsDto>> GetOccupancyAnalytics([FromQuery] int days = 30)
    {
        try
        {
            if (days <= 0 || days > 365)
                return BadRequest(new ErrorResponse { Code = "INVALID_DAYS", Message = "Days must be between 1 and 365" });

            var analytics = await _dashboardService.GetOccupancyAnalyticsAsync(ClientId, days);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetOccupancyAnalytics");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ClientAdmin,SchoolAdmin,SystemAdmin")]
public class ResidentsController : ControllerBase
{
    private readonly IDataStore _dataStore;
    private readonly IAuditingService _auditingService;
    private readonly ILogger<ResidentsController> _logger;

    private Guid ClientId => new(User.FindFirst("ClientId")?.Value ?? "00000000-0000-0000-0000-000000000001");
    private Guid UserId => new(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.Empty.ToString());

    public ResidentsController(IDataStore dataStore, IAuditingService auditingService, ILogger<ResidentsController> logger)
    {
        _dataStore = dataStore;
        _auditingService = auditingService;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<Resident>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResponse<Resident>>> GetResidents([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
    {
        try
        {
            var result = await _dataStore.GetResidentsAsync(ClientId, page, pageSize, search);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching residents");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Resident>> GetResident(Guid id)
    {
        try
        {
            var resident = await _dataStore.GetResidentByIdAsync(id);
            if (resident == null || resident.ClientId != ClientId)
                return NotFound();

            return Ok(resident);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching resident {ResidentId}", id);
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VisitorsController : ControllerBase
{
    private readonly IDataStore _dataStore;
    private readonly ILogger<VisitorsController> _logger;

    private Guid ClientId => new(User.FindFirst("ClientId")?.Value ?? "00000000-0000-0000-0000-000000000001");

    public VisitorsController(IDataStore dataStore, ILogger<VisitorsController> logger)
    {
        _dataStore = dataStore;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<Visitor>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResponse<Visitor>>> GetVisitors(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var result = await _dataStore.GetVisitorsAsync(ClientId, page, pageSize, fromDate, toDate);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching visitors");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Visitor>> GetVisitor(Guid id)
    {
        try
        {
            var visitor = await _dataStore.GetVisitorByIdAsync(id);
            if (visitor == null || visitor.ClientId != ClientId)
                return NotFound();

            return Ok(visitor);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching visitor {VisitorId}", id);
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ClientAdmin,SchoolAdmin,SystemAdmin")]
public class VendorsController : ControllerBase
{
    private readonly IDataStore _dataStore;
    private readonly ILogger<VendorsController> _logger;

    private Guid ClientId => new(User.FindFirst("ClientId")?.Value ?? "00000000-0000-0000-0000-000000000001");

    public VendorsController(IDataStore dataStore, ILogger<VendorsController> logger)
    {
        _dataStore = dataStore;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<Vendor>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResponse<Vendor>>> GetVendors([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            var result = await _dataStore.GetVendorsAsync(ClientId, page, pageSize);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching vendors");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Vendor>> GetVendor(Guid id)
    {
        try
        {
            var vendor = await _dataStore.GetVendorByIdAsync(id);
            if (vendor == null || vendor.ClientId != ClientId)
                return NotFound();

            return Ok(vendor);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching vendor {VendorId}", id);
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IDataStore _dataStore;
    private readonly ILogger<InvoicesController> _logger;

    private Guid ClientId => new(User.FindFirst("ClientId")?.Value ?? "00000000-0000-0000-0000-000000000001");

    public InvoicesController(IDataStore dataStore, ILogger<InvoicesController> logger)
    {
        _dataStore = dataStore;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<Invoice>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResponse<Invoice>>> GetInvoices([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null)
    {
        try
        {
            var result = await _dataStore.GetInvoicesAsync(ClientId, page, pageSize, status);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching invoices");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Invoice>> GetInvoice(Guid id)
    {
        try
        {
            var invoice = await _dataStore.GetInvoiceByIdAsync(id);
            if (invoice == null || invoice.ClientId != ClientId)
                return NotFound();

            return Ok(invoice);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching invoice {InvoiceId}", id);
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthenticationService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, [FromQuery] Guid? clientId = null)
    {
        try
        {
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
                return BadRequest(new ErrorResponse { Code = "INVALID_INPUT", Message = "Email and password are required" });

            var actualClientId = clientId ?? new Guid("00000000-0000-0000-0000-000000000001");
            var response = await _authService.AuthenticateAsync(request, actualClientId);

            if (response == null)
                return Unauthorized(new ErrorResponse { Code = "INVALID_CREDENTIALS", Message = "Invalid email or password" });

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login error");
            return StatusCode(500, new ErrorResponse { Code = "INTERNAL_ERROR", Message = ex.Message });
        }
    }
}
