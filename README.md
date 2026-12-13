# IskoRent
### PUP Lagoon Equipment Rental and Inventory Management System

IskoRent is a web-based equipment rental and inventory management system designed for the Polytechnic University of the Philippines (PUP) Manila Lagoon. It aims to organize the process of browsing, requesting, managing, releasing, and returning rentable equipment.

The system is being developed as an academic project using ASP.NET Core MVC and Microsoft SQL Server.

## Setup for Grading (Windows)

### 1. Install the Prerequisites Once

- Install an up-to-date [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), including .NET and ASP.NET Core runtimes **10.0.16 or later in the 10.0 series**.
- Install [SQL Server Express LocalDB](https://www.microsoft.com/en-us/download/details.aspx?id=108836): run the Express installer, select **Download Media > LocalDB**, then open the downloaded `SqlLocalDB.msi` and complete installation.
- Open a new PowerShell window after installation. Internet access is required for the first package/tool restore.

Visual Studio and a separate global EF tool installation are not required for this setup.

### 2. Get the Project from the `develop` Branch

Download and extract the [develop branch ZIP](https://github.com/htmleeyam/IskoRent/archive/refs/heads/develop.zip), or clone it if Git is installed:

```powershell
git clone --branch develop https://github.com/htmleeyam/IskoRent.git
cd IskoRent
```

For a ZIP download, open PowerShell in the extracted folder containing `setup.ps1` and `IskoRent.csproj`.

### 3. Run Setup and Choose Admin Credentials

Stop any running copy of IskoRent, then run:

```powershell
.\setup.ps1
```

If Windows blocks execution of the downloaded script, run it with a policy override for this process only:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\setup.ps1
```

The script checks prerequisites, restores dependencies and the pinned project-local EF tool, starts LocalDB, and prompts for initial Admin credentials if none are saved:

- **Email:** press Enter to use `admin@iskorent.local`, or enter a separate Admin email that has not been used for a student account.
- **Full name:** press Enter to use `Local Administrator`, or enter a name.
- **Password:** choose your own password with at least eight characters, including uppercase, lowercase, and a number. There is no default password.

It then applies the database migrations, prepares HTTPS, and starts the application. Approve the Windows development-certificate prompt if shown.

### 4. Sign In and Evaluate

Once the server starts, open [the login page](https://localhost:7247/Account/Login) and sign in with the Admin email and password configured during setup.

Student accounts can be created through **Register**; the Admin can create Stall Personnel accounts. Each computer has its own database, so accounts and records from another developer's computer are not included.

Press **Ctrl+C** in PowerShell to stop the server. For later sessions, run `.\setup.ps1` again and use the same login. Existing records and saved credentials are reused; rerunning setup does **not** reset an existing Admin's password. Admin credentials are stored in local .NET User Secrets, outside the repository.

Optional setup commands:

```powershell
.\setup.ps1 -CheckOnly   # Check prerequisites without changing the database or settings
.\setup.ps1 -SkipLaunch  # Complete setup without starting the server
```

For individual commands and troubleshooting, see [Manual Developer Setup](#manual-developer-setup).

## Project Overview

The system is intended to support students, stall personnel, and administrators in managing equipment rental activities within the PUP Manila Lagoon.

## Current Implemented Features

### Authentication and Account Management
- Student registration and login.
- User logout.
- ASP.NET Core Identity authentication.
- Role-based authorization.
- Admin account initialization through configuration and User Secrets.
- Admin-created Stall Personnel accounts.
- Temporary password generation for newly created personnel accounts.
- Forced password change upon first login using a temporary password.
- Account activation checks during login.

### User Roles

| Role | Current Access |
|---|---|
| Student | Register, log in, and access student-authorized pages. |
| Stall Personnel | Log in using an account created by an Admin. |
| Administrator | Manage user accounts and Lagoon stalls. |

### Administrator Features
- View and search user accounts.
- Create Stall Personnel accounts.
- Assign personnel to a stall.
- Generate temporary passwords.
- Manage Lagoon stalls.
- Create, edit, activate, and deactivate stalls.

### Website Interface
- Public homepage.
- Shared navigation layout.
- Admin-only navigation links for User Management and Stall Management.
- Responsive Bootstrap-based layout.
- PUP-inspired maroon and gold color palette.

### Database Initialization
- Entity Framework Core Code-First approach.
- Database schema managed through EF Core migrations.
- Automatic creation of predefined Identity roles.
- Automatic initialization of sample Lagoon stalls.
- Optional initial Admin account creation through configuration.

## Technologies Used

- C#
- ASP.NET Core MVC (.NET 10)
- ASP.NET Core Identity
- Entity Framework Core 10
- Microsoft SQL Server
- SQL Server LocalDB
- Bootstrap
- HTML
- CSS
- JavaScript
- Git and GitHub

## Developer Requirements

Before running the project, install:

1. Visual Studio 2022 or a compatible .NET development environment.
2. An up-to-date .NET 10 SDK with .NET and ASP.NET Core runtimes 10.0.16 or later in the 10.0 series.
3. SQL Server LocalDB.
4. Entity Framework Core CLI tools.
5. Git.

## Manual Developer Setup

For the guided grading flow, see [Setup for Grading](#setup-for-grading-windows). The individual commands below are available for development and troubleshooting.

### 1. Clone the Repository

```powershell
git clone --branch develop https://github.com/htmleeyam/IskoRent.git
cd IskoRent
```

### 2. Restore Dependencies

Run this command from the directory containing `IskoRent.csproj`:

```powershell
dotnet restore
```

### 3. Configure the Initial Admin Account

IskoRent uses .NET User Secrets to store the credentials for its initial Admin account.

The project already contains a `UserSecretsId`, so there is no need to initialize User Secrets again.

Configure your own local Admin credentials:

```powershell
dotnet user-secrets set "AdminBootstrap:Email" "admin@iskorent.local"

dotnet user-secrets set "AdminBootstrap:FullName" "IskoRent Administrator"

dotnet user-secrets set "AdminBootstrap:Password" "YourOwnStrongPassword123"
```

Use a strong password that satisfies the application's Identity password requirements.

**Important:** User Secrets are stored locally and are not shared through GitHub. Each developer must configure their own Admin credentials.

### 4. Configure the Database

The default connection string in `appsettings.json` uses SQL Server LocalDB:

```text
(localdb)\MSSQLLocalDB
```

The database name is:

```text
IskoRentDb
```

Each developer will have an independent local database. Records created on one developer's computer are not automatically transferred to other developers.

If you use a different SQL Server instance, update the `DefaultConnection` connection string accordingly.

### 5. Install EF Core CLI Tools

If the Entity Framework Core CLI is not yet installed:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

If it is already installed, verify its version:

```powershell
dotnet ef --version
```

### 6. Apply Database Migrations

Create the local database and apply the existing migrations:

```powershell
dotnet ef database update
```

### 7. Run the Application

```powershell
dotnet run
```

Open the HTTPS or HTTP address displayed in the terminal.

The application initializes the configured Identity roles, initial Admin account, and sample Lagoon stalls during startup.

## Database Information

The application uses Entity Framework Core Code-First with Microsoft SQL Server.

### Identity Tables

ASP.NET Core Identity manages user authentication and role information through its Identity tables, including:

- AspNetUsers
- AspNetRoles
- AspNetUserRoles
- Other ASP.NET Core Identity tables

### Business Tables

The database also includes the following IskoRent entities:

- Stalls
- EquipmentCategories
- Equipment
- RentalTransactions
- RentalDetails
- RentalStatusHistory

The database schema and relationships are maintained through EF Core migrations.

## Current Development Status

### Implemented
- Database and Identity configuration.
- Database migrations.
- Role initialization.
- Initial Admin account seeding.
- Sample stall initialization.
- Student registration and login.
- Admin User Management.
- Admin Stall Management.
- Temporary personnel passwords and forced password changes.
- Homepage and shared navigation layout.
- Admin-only navigation links.

### Pending Development
- Equipment Management.
- Student equipment browsing and rental requests.
- Rental request approval and rejection.
- Equipment release and return processing.
- Additional testing and interface improvements.

Features listed as pending are not yet considered completed functionality.

## Git Workflow

The project uses Git branches to organize development.

- `main` – stable project version.
- `develop` – integration branch.
- Feature branches – individual development tasks.

Current feature branch:

```text
feature/authentication
```

Contributors should coordinate before merging changes into the integration branch.

## Security Notes

- Never commit passwords, User Secrets, or other sensitive credentials.
- Do not upload personal database files to the repository.
- Each developer should configure their own local Admin credentials.
- Use the provided EF Core migrations to create or update the local database.
- Role-based authorization must remain enabled for protected pages.

## Project Repository

[IskoRent – GitHub](https://github.com/htmleeyam/IskoRent)

---

*IskoRent is an academic project developed for educational purposes. It is not an official PUP information system.*
