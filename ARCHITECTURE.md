# Architecture Documentation

This document outlines the architecture of the Hospital Management System built with ASP.NET Core 8 following Clean Architecture principles.

## Clean Architecture

The solution is organized following the principles of Clean Architecture:

![Clean Architecture](https://blog.cleancoder.com/uncle-bob/images/2012-08-13-the-clean-architecture/CleanArchitecture.jpg)

### Core Principles

1. **Independence of frameworks**: The business logic does not depend on external frameworks.
2. **Testability**: All business rules can be tested without external elements (UI, database, etc.).
3. **Independence of UI**: The UI can change without changing the rest of the system.
4. **Independence of database**: The business rules don't depend on the database.
5. **Independence of external agencies**: The business rules don't know anything about the outside world.

## Layer Responsibilities

### Domain Layer (HospitalManagement.Domain)

- Contains enterprise-wide business rules and entities
- Has no dependencies on other layers or external frameworks
- Defines interfaces for repositories and other services
- Represents the core business concepts and rules

Key components:
- Domain entities (Patient, Doctor, Appointment, etc.)
- Value objects
- Domain exceptions
- Repository interfaces
- Domain services and interfaces

### Application Layer (HospitalManagement.Application)

- Contains application-specific business rules and use cases
- Orchestrates the flow of data and enforces business rules
- Depends only on the Domain layer
- Defines interfaces for infrastructure concerns

Key components:
- DTOs (Data Transfer Objects)
- Application service interfaces
- Application services implementations
- Validators
- Mappers (AutoMapper profiles)
- Command and query objects (MediatR)

### Infrastructure Layer (HospitalManagement.Infrastructure)

- Contains implementations of interfaces defined in inner layers
- Provides implementations for data access, external services, etc.
- Highly coupled with external frameworks and libraries

Key components:
- Repository implementations
- Database context (Entity Framework Core)
- Migrations
- External service implementations
- Authentication implementations
- Logging implementations

### Web Layer (HospitalManagement.Web)

- Contains the UI and API controllers
- Depends on all other layers
- Responsible for handling HTTP requests and returning responses
- Configures and wires up all dependencies

Key components:
- API controllers
- Razor Pages
- Filters
- Middleware configurations
- Dependency injection setup
- View models and mappings

## Data Flow

1. The Web layer receives a request
2. The request is mapped to a command or query
3. The Application layer processes the command or query using domain entities and services
4. The Domain layer enforces business rules
5. The Infrastructure layer handles data persistence or external service calls
6. The result flows back up through the layers
7. The Web layer returns a response

## Key Design Patterns

### Repository Pattern

- Abstracts data access logic
- Allows for swapping out the data source without affecting business logic
- Implementations are in the Infrastructure layer, interfaces in the Domain layer

Example:
```csharp
public interface IPatientRepository
{
    Task<Patient> GetByIdAsync(int id);
    Task<IEnumerable<Patient>> GetAllAsync();
    Task AddAsync(Patient patient);
    void Update(Patient patient);
    void Delete(Patient patient);
}
```

### Unit of Work Pattern

- Coordinates the work of multiple repositories
- Ensures consistency across repositories
- Provides a single transaction scope

Example:
```csharp
public interface IUnitOfWork
{
    IPatientRepository Patients { get; }
    IDoctorRepository Doctors { get; }
    IAppointmentRepository Appointments { get; }
    Task<int> SaveChangesAsync();
}
```

### Mediator Pattern

- Decouples request handling from request processing
- Centralizes request handling and validation
- Enables cross-cutting concerns like logging and validation

Example:
```csharp
public class GetPatientByIdQuery : IRequest<PatientDto>
{
    public int PatientId { get; set; }
}

public class GetPatientByIdQueryHandler : IRequestHandler<GetPatientByIdQuery, PatientDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetPatientByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PatientDto> Handle(GetPatientByIdQuery request, CancellationToken cancellationToken)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(request.PatientId);
        return _mapper.Map<PatientDto>(patient);
    }
}
```

### Factory Pattern

- Creates complex objects
- Hides implementation details
- Used for creating entities with complex business rules

### Specification Pattern

- Encapsulates query logic
- Makes complex queries reusable
- Combines multiple specifications into more complex ones

## Dependency Injection

The application uses the built-in ASP.NET Core dependency injection container. Dependencies are registered in:

- `HospitalManagement.Application/DependencyInjection.cs`
- `HospitalManagement.Infrastructure/DependencyInjection.cs`
- `HospitalManagement.Web/Program.cs`

## Entity Framework Core

Entity Framework Core is used as the primary ORM with the following configurations:

- Code-first approach
- Fluent API for entity configuration
- Repository pattern for data access abstraction
- Migrations for database schema changes

## Authentication and Authorization

- JWT Bearer token authentication for API endpoints
- Cookie authentication for web pages
- Role-based authorization with ASP.NET Core Identity
- Claims-based authorization for fine-grained permissions

## Testing Approach

The solution supports several types of tests:

- **Unit Tests**: Test individual components in isolation
- **Integration Tests**: Test components working together, including data access
- **API Tests**: Test API endpoints with in-memory web server

Test projects:
- `HospitalManagement.UnitTests`
- `HospitalManagement.IntegrationTests`

## Conclusion

This architecture provides a solid foundation for building a maintainable and scalable application. The separation of concerns allows for independent development and testing of different parts of the system, while the use of dependency injection ensures loose coupling between components.