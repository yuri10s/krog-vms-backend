# Krog-VMS Backend

Unified `.NET Core 8` backend for **Krog-VMS** (non-school users) and **Krog-VAMS** (schools) frontends.

## 📋 Features

- ✅ **Multi-tenant architecture** - Isolate data per organization
- ✅ **JWT Authentication** - Secure token-based auth with 1-hour expiry
- ✅ **Role-Based Access Control (RBAC)** - 6 roles: SystemAdmin, SchoolAdmin, ClientAdmin, Guard, Teacher, Parent
- ✅ **Dashboard API** - 7 endpoints for analytics and management
- ✅ **SignalR Real-time** - WebSocket notifications for check-ins, occupancy, invoices
- ✅ **Comprehensive Logging** - Serilog with file and console output
- ✅ **Full API Documentation** - Swagger/OpenAPI at `/`
- ✅ **Production-ready** - Docker support, health checks, error handling

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK ([download](https://dotnet.microsoft.com/download/dotnet/8.0))
- Docker (optional, for containerized deployment)

### Installation

```bash
# Clone repository
git clone https://github.com/yuri10s/krog-vms-backend.git
cd krog-vms-backend

# Restore dependencies
dotnet restore

# Run development server
dotnet run --configuration Development

# Server starts at: http://localhost:5000
# API docs: http://localhost:5000/
```

### Configuration

Edit `appsettings.Development.json`:

```json
{
  "Jwt": {
    "Key": "your-secret-key-at-least-32-chars",
    "Issuer": "krog-vms-backend",
    "Audience": "krog-vms-frontend"
  },
  "AllowedOrigins": [
    "http://localhost:5173",
    "http://localhost:3000"
  ]
}
```

## 📚 API Endpoints

### Authentication
- `POST /api/auth/login` - Authenticate user and get JWT token

### Dashboard (require JWT token)
- `GET /api/dashboard/overview` - KPI metrics
- `GET /api/dashboard/analytics/visitors` - Visitor trends (30 days default)
- `GET /api/dashboard/analytics/billing` - Revenue trends (12 months default)
- `GET /api/dashboard/analytics/occupancy` - Occupancy rates (30 days default)

### Management (require role)
- `GET /api/residents` - List residents (paginated)
- `GET /api/visitors` - List visitors (paginated, date filterable)
- `GET /api/vendors` - List vendors (paginated)
- `GET /api/invoices` - List invoices (paginated, status filterable)

### Real-time (WebSocket)
- `ws://localhost:5000/hubs/notifications` - SignalR connection for real-time updates

### Health Check
- `GET /health` - Server status

## 🔐 Authentication Flow

1. **Login**: POST `/api/auth/login` with email & password
2. **Receive**: JWT token (1-hour expiry) + ClientId
3. **Use**: Add `Authorization: Bearer <token>` to all requests
4. **Multi-tenant**: Include `X-Client-ID: <guid>` header for tenant isolation

### Example Request

```bash
curl -X GET http://localhost:5000/api/dashboard/overview \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..." \
  -H "X-Client-ID: 00000000-0000-0000-0000-000000000001"
```

## 📊 Data Models

### User
- Id, Email, FullName, PhoneNumber
- Role (SystemAdmin, SchoolAdmin, ClientAdmin, Guard, Teacher, Parent)
- ClientId (tenant isolation), IsActive, TwoFactorEnabled

### Resident
- Id, ClientId, FullName, RoomNumber
- PhoneNumber, Email, CheckInTime, CreatedAt

### Visitor
- Id, ClientId, FullName, PhoneNumber, Email
- VehicleLicensePlate, PurposeOfVisit, HostName
- Status (CheckedIn, CheckedOut, NoShow), Type (PreRegistered, WalkIn)
- CheckInTime, CheckOutTime

### Vendor
- Id, ClientId, CompanyName, ContactPerson
- PhoneNumber, Email, ServiceCategory, IsActive

### Invoice
- Id, ClientId, VendorId, InvoiceNumber
- InvoiceDate, Amount, Status (Pending, Approved, Paid, Rejected)
- Description, CreatedAt, UpdatedAt

## 🧪 Testing

### Manual Testing (Swagger)
1. Navigate to `http://localhost:5000`
2. Click "Authorize" button
3. Login and copy token
4. Paste token in Swagger authorization form
5. Try endpoints with "Try it out"

### Test Credentials (Development)
```
Email: admin@test.com
Password: password123
ClientId: 00000000-0000-0000-0000-000000000001
```

## 🐳 Docker Deployment

```bash
# Build image
docker build -t krog-vms-backend:latest .

# Run container
docker run -d \
  -p 5000:5000 \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e Jwt__Key="your-secret-key" \
  --name krog-backend \
  krog-vms-backend:latest

# Check health
curl http://localhost:5000/health
```

## 📝 Logging

Logs written to:
- **Console**: Real-time output during development
- **Files**: `logs/app-YYYY-MM-DD.txt` (daily rolling)

Configure in `appsettings.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft": "Warning"
    }
  }
}
```

## 🔄 Real-time WebSocket (SignalR)

### Connect
```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:5000/hubs/notifications", {
        accessTokenFactory: () => token
    })
    .withAutomaticReconnect()
    .build();

await connection.start();
```

### Listen to Events
```javascript
connection.on("ReceiveNotification", (data) => {
    console.log("Notification:", data.Title, data.Message);
});

connection.on("VisitorCheckIn", (data) => {
    console.log(`${data.VisitorName} checked in with ${data.HostName}`);
});

connection.on("OccupancyUpdate", (data) => {
    console.log(`Occupancy: ${data.OccupancyRate}%`);
});

connection.on("InvoiceStatusUpdate", (data) => {
    console.log(`Invoice ${data.InvoiceId} status: ${data.Status}`);
});
```

### Send Events
```javascript
// From server: await notificationHub.SendUserNotification(userId, "Title", "Message");
// From server: await notificationHub.SendGroupNotification($"client-{clientId}", "Title", "Message");
```

## 🏗️ Architecture

```
krog-vms-backend/
├── Program.cs                 # Startup & DI configuration
├── Models.cs                  # Domain models & DTOs
├── Controllers.cs             # API endpoints (Dashboard, Residents, etc.)
├── Services.cs                # Business logic (Authentication, Dashboard, Notifications)
├── Data.cs                    # IDataStore interface & in-memory implementation
├── Middleware.cs              # Custom middleware (logging, error handling, tenant resolution)
├── Hubs.cs                    # SignalR hub for real-time features
├── Dockerfile                 # Container image definition
├── appsettings.json           # Production configuration
├── appsettings.Development.json  # Development configuration
├── krog-vms-backend.csproj    # Project file & NuGet packages
└── .gitignore                 # Git exclusions
```

## 🔄 Database Integration (TODO)

Currently uses **in-memory mock data**. For production, replace `IDataStore` implementation:

1. Create `EF` folder with `AppDbContext` (Entity Framework Core)
2. Implement models with EF navigation properties
3. Replace `InMemoryDataStore` with `EntityFrameworkDataStore`
4. Add migrations: `dotnet ef migrations add Initial`
5. Update connection string in `appsettings.json`

Example:
```csharp
public class AppDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Resident> Residents { get; set; }
    // ... other entities
}
```

## 🛡️ Security Considerations

- ✅ JWT expiry: 1 hour
- ✅ Tenant isolation via `ClientId` claim & header validation
- ✅ Role-based authorization on controllers
- ✅ CORS restricted to configured origins
- ✅ HTTPS enforced in production
- ✅ Password hashed with BCrypt
- ⚠️ **TODO**: Rate limiting, SQL injection prevention (EF), CSRF tokens

## 📦 Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.AspNetCore.Authentication.JwtBearer | 8.0.11 | JWT authentication |
| Microsoft.AspNetCore.SignalR.Core | 1.1.0 | Real-time WebSocket |
| Serilog | 4.0.1 | Structured logging |
| FluentValidation | 11.9.1 | Input validation |
| FirebaseAdmin | 2.4.1 | Push notifications (TODO) |

## 📄 License

MIT © 2024 Krog Team

## 🤝 Contributing

1. Create feature branch: `git checkout -b feature/name`
2. Commit changes: `git commit -m "Add feature"`
3. Push: `git push origin feature/name`
4. Create Pull Request

## 📧 Support

For issues, feature requests, or questions:
- **GitHub Issues**: [yuri10s/krog-vms-backend/issues](https://github.com/yuri10s/krog-vms-backend/issues)
- **Email**: support@krog.com
