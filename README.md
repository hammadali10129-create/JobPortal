# Member 3 – Authentication, Admin & System Integration
## Hafiz Hammad Ali (F20230652)

---

## Project Structure

```
JobPortal/
├── Models/
│   ├── ApplicationUser.cs          # Extends IdentityUser
│   ├── JobPosting.cs               # JobPosting, JobApplication, ActivityLog
│   └── ViewModels/
│       └── AccountViewModels.cs    # All ViewModels (Register, Login, Dashboard, etc.)
│
├── Data/
│   └── ApplicationDbContext.cs     # EF Core + Identity + Role + Admin seeding
│
├── Controllers/
│   ├── AccountController.cs        # Register, Login, Logout
│   └── AdminController.cs          # Dashboard, Users, Jobs, ActivityLogs
│
├── Services/
│   └── AdminService.cs             # IActivityLogService + IAdminService
│
├── Views/
│   ├── Account/
│   │   ├── Login.cshtml
│   │   └── Register.cshtml
│   ├── Admin/
│   │   ├── Dashboard.cshtml        # Stats + Charts + Pending Jobs
│   │   └── Users.cshtml            # User management table
│   └── Shared/
│       └── _AdminLayout.cshtml     # Sidebar layout
│
├── Program.cs                      # Identity + Auth + Policy configuration
├── appsettings.json
└── JobPortal.csproj
```

---

## Setup Instructions

### 1. Install NuGet Packages
```bash
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.AspNetCore.Identity.UI
```

### 2. Update Connection String
In `appsettings.json`, update:
```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=JobPortalDB;Trusted_Connection=True;"
```

### 3. Apply Migrations
```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 4. Default Admin Credentials
- **Email:** `admin@jobportal.com`
- **Password:** `Admin@123!`

---

## Features Implemented

### Authentication (ASP.NET Core Identity)
- User registration with role selection (JobSeeker / Employer)
- Secure login with lockout after 5 failed attempts (15 min lockout)
- Remember Me / Sliding session (8 hours)
- Logout with activity logging
- Secure cookies (HttpOnly + Secure)

### Role-Based Authorization
| Role       | Access                                          |
|------------|------------------------------------------------|
| Admin      | Full system access, dashboard, user management |
| Employer   | Post jobs, view applications                   |
| JobSeeker  | Browse jobs, apply                             |

### Admin Dashboard
- **Stats Cards:** Total Users, Total Jobs, Pending Jobs, Total Applications, Active Today
- **Charts:** Monthly Registrations (Bar), Job Status Distribution (Doughnut)
- **Pending Jobs Table:** Quick Approve / Reject with modal note
- **Recent Activity Feed:** Latest 10 system events

### User Management
- View all users with role, status, join date, last login
- Search + filter by role and status (client-side)
- Edit user (name, email, role, active status, bio)
- Toggle active/inactive status
- Delete user (with self-delete protection)

### Job Approval System
- Filter jobs by Pending / Approved / Rejected
- Approve: one-click, records admin + timestamp
- Reject: requires rejection reason (stored in AdminNote)

### Activity Logging
- Every Login, Logout, Register, Edit, Delete, Approve, Reject is logged
- Stored with UserId, Action, Details, IP, Timestamp
- Paginated log view (25 per page)

### System Integration
- `Program.cs` wires all services, middleware, and policies
- Auto-migrates DB on startup
- Role-based redirect after login (Admin → Dashboard, Employer → Jobs, JobSeeker → Home)
- Seeded admin user and 3 roles on first run

---

## Integration with Other Members

| Member     | Integration Point                                |
|------------|--------------------------------------------------|
| Member 1   | JobPosting model shared; Employer posts go through approval flow |
| Member 2   | JobApplication model shared; applications visible in AdminController |
| Member 4   | Shared `_Layout.cshtml`; auth state drives nav visibility |

---

## EF Migration Commands (Reference)
```bash
# Add migration
dotnet ef migrations add <MigrationName>

# Apply to DB
dotnet ef database update

# Revert last migration
dotnet ef migrations remove
```
