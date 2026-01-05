# Hospital Management System

A modern hospital management system built with ASP.NET Core 8 following Clean Architecture principles. This application is migrated from a legacy ASP.NET Web Forms application.

## Project Structure

The solution follows Clean Architecture with the following layers:

- **HospitalManagement.Domain**: Contains enterprise business rules, entities, and interfaces.
- **HospitalManagement.Application**: Contains application business rules, DTOs, and service interfaces.
- **HospitalManagement.Infrastructure**: Contains frameworks and implementation details (databases, external services).
- **HospitalManagement.Web**: Contains the web interface, API controllers, and Razor Pages.

## Features

- Patient management
- Doctor management
- Appointment scheduling
- Treatment history tracking
- Billing system
- Department management
- Staff management
- Authentication and authorization
- Role-based access control

## Getting Started

### Prerequisites

- .NET 8 SDK
- SQL Server
- Visual Studio 2022 or Visual Studio Code

### Database Setup

1. Update the connection string in `appsettings.json` to point to your SQL Server instance:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER;Database=HospitalManagement;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

2. Apply migrations to create the database:

```bash
cd src/HospitalManagement.Web
dotnet ef database update
```

### Running the Application

```bash
cd src/HospitalManagement.Web
dotnet run
```

Navigate to `https://localhost:5001` in your browser.

## API Documentation

The API documentation is available at `/swagger` when running in development mode.

## Authentication

The application uses JWT Bearer tokens for API authentication and cookies for web authentication.

## User Types

- **Patient**: Regular users who can book appointments and view their medical records.
- **Doctor**: Healthcare providers who can manage appointments and patient records.
- **Admin**: System administrators who can manage the entire system.

## Key Files and Directories

- `src/HospitalManagement.Domain/Entities`: Domain entities
- `src/HospitalManagement.Application/Interfaces`: Service interfaces
- `src/HospitalManagement.Infrastructure/Repositories`: Repository implementations
- `src/HospitalManagement.Web/Controllers`: API controllers
- `src/HospitalManagement.Web/Pages`: Razor Pages UI

## Migrations

To create a new migration:

```bash
cd src/HospitalManagement.Web
dotnet ef migrations add MigrationName --project ../HospitalManagement.Infrastructure
```

To apply migrations:

```bash
dotnet ef database update
```

## Testing

```bash
dotnet test
```

## Architecture

The application follows Clean Architecture principles:

1. **Domain Layer**: Core business entities and rules
2. **Application Layer**: Use cases and application-specific business rules
3. **Infrastructure Layer**: External concerns like databases and external services
4. **Presentation Layer**: UI and API endpoints

## Migration Notes

This project was migrated from a legacy ASP.NET Web Forms application. Key changes include:

- Replaced Web Forms with ASP.NET Core Razor Pages and Web API
- Replaced ADO.NET with Entity Framework Core and Dapper
- Replaced form-based authentication with JWT and cookie authentication
- Implemented Clean Architecture for better separation of concerns
- Added comprehensive unit and integration tests