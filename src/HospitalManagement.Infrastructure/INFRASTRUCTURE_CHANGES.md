# Infrastructure Layer Changes Documentation

## Overview

This document describes the changes made to the Infrastructure layer to:
1. Use the scaffolded DbContext and DbModels instead of the manually-created ApplicationDbContext
2. **Migrate from ASP.NET Identity to use LoginTable for authentication**

---

## Why These Changes Were Made

### Problem 1: Database Schema Mismatch
The original `ApplicationDbContext` was manually created with entity configurations that did not match the actual database schema. This caused synchronization issues between the EF Core model and the database.

### Problem 2: Dual Authentication Systems
The application was using ASP.NET Identity tables while the existing database already had a `LoginTable` for authentication. This created complexity and data duplication.

### Solution
Use database-first approach by:
1. Using the scaffolded `HospitalDbContext` generated from the existing database
2. Using scaffolded `DbModels` that accurately represent database tables
3. Creating AutoMapper mappings to translate between Domain entities and DbModels
4. **Using `LoginTable` for authentication instead of ASP.NET Identity**

---

## What Changed

### Files Deleted
| File | Reason |
|------|--------|
| `Data/ApplicationDbContext.cs` | Replaced by scaffolded `HospitalDbContext` |
| `Data/ApplicationDbContextFactory.cs` | Replaced by `HospitalDbContextFactory` |
| `Data/Identity/IdentityDbContext.cs` | No longer needed - using LoginTable |

### Files Created
| File | Purpose |
|------|---------|
| `Mappings/DbModelMappingProfile.cs` | AutoMapper profile for Domain Entity ↔ DbModel translation |
| `Data/HospitalDbContextFactory.cs` | Design-time factory for scaffolded context |
| `Repositories/TreatmentHistoryRepository.cs` | Specialized repository (data embedded in Appointment) |
| `Repositories/BillRepository.cs` | Specialized repository (data embedded in Appointment) |
| `Services/LoginTableAuthService.cs` | **Authentication using LoginTable instead of Identity** |

### Files Modified
| File | Changes |
|------|---------|
| `DependencyInjection.cs` | Register HospitalDbContext, AutoMapper, LoginTableAuthService |
| `Repositories/Repository.cs` | Use HospitalDbContext with AutoMapper for translation |
| `Repositories/UnitOfWork.cs` | Use HospitalDbContext and typed repositories |
| `HospitalManagement.Infrastructure.csproj` | Added AutoMapper packages |

### Web Layer Changes
| File | Changes |
|------|---------|
| `Program.cs` | Removed ASP.NET Identity setup, uses JWT + Cookie auth only |

---

## Authentication Migration: ASP.NET Identity → LoginTable

### Why This Migration?

The scaffolded database already contains a `LoginTable` that stores:
- `LoginID` - Primary key
- `Email` - User email (unique)
- `Password` - User password
- `Type` - User type (1=Patient, 2=Doctor, 3=Admin)

Using LoginTable eliminates the need for separate ASP.NET Identity tables and keeps authentication in sync with the existing database design.

### How Authentication Now Works

```
┌─────────────────────────────────────────────────────────────────┐
│                        LOGIN FLOW                               │
├─────────────────────────────────────────────────────────────────┤
│  1. User submits email/password                                 │
│  2. LoginTableAuthService queries LoginTable                    │
│  3. Password validated against LoginTable.Password              │
│  4. User details fetched from Patient/Doctor table              │
│  5. JWT token generated with user claims                        │
│  6. Token returned to client                                    │
└─────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────┐
│                     REGISTRATION FLOW                           │
├─────────────────────────────────────────────────────────────────┤
│  1. User submits registration data                              │
│  2. LoginTableAuthService creates LoginTable entry              │
│  3. Patient record created with PatientID = LoginID             │
│  4. Success returned                                            │
└─────────────────────────────────────────────────────────────────┘
```

### LoginTable Schema
```sql
CREATE TABLE LoginTable (
    LoginID INT PRIMARY KEY,
    Email VARCHAR(30) UNIQUE NOT NULL,
    Password VARCHAR(20) NOT NULL,
    Type INT NOT NULL  -- 1=Patient, 2=Doctor, 3=Admin
);
```

### User Type Mapping
| Type | Role | Entity Table |
|------|------|--------------|
| 1 | Patient | Patient (PatientID = LoginID) |
| 2 | Doctor | Doctor (DoctorID = LoginID) |
| 3 | Admin | N/A (Admin only) |

### JWT Token Claims
The `LoginTableAuthService` generates JWT tokens with these claims:
- `sub` - Email
- `email` - Email  
- `uid` - LoginID
- `user_type` - Type (1, 2, or 3)
- `role` - Role name (Patient, Doctor, Admin)
- `patient_id` / `doctor_id` / `staff_id` - Entity-specific ID

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                     APPLICATION LAYER                           │
│  (Uses Domain Entities - No changes required)                   │
│  IAuthService interface remains unchanged                       │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                   INFRASTRUCTURE LAYER                          │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │              AutoMapper (DbModelMappingProfile)          │   │
│  │         Domain Entity ←────────────→ DbModel             │   │
│  └─────────────────────────────────────────────────────────┘   │
│                              │                                  │
│  ┌─────────────────────┐    │    ┌─────────────────────────┐   │
│  │   Repository<T,TDb> │◄───┴───►│    HospitalDbContext    │   │
│  │    (Domain Entity)  │         │    (Scaffolded DbModels)│   │
│  └─────────────────────┘         └─────────────────────────┘   │
│                                           │                     │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │              LoginTableAuthService                       │   │
│  │         (Implements IAuthService using LoginTable)       │   │
│  └─────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                        DATABASE                                 │
│  LoginTable, Patient, Doctor, Appointment, etc.                 │
│  (Existing schema - unchanged)                                  │
└─────────────────────────────────────────────────────────────────┘
```

---

## Data Flow

### Read Operations
1. Application layer calls `IRepository<Patient>.GetAll()`
2. Repository queries `HospitalDbContext.Patients` (DbModels.Patient)
3. AutoMapper projects DbModels.Patient → Domain.Patient
4. Application receives Domain.Patient entities

### Write Operations
1. Application layer calls `IRepository<Patient>.AddAsync(domainPatient)`
2. AutoMapper maps Domain.Patient → DbModels.Patient
3. Repository adds DbModels.Patient to HospitalDbContext
4. `UnitOfWork.SaveChangesAsync()` persists changes

### Authentication Operations
1. Application layer calls `IAuthService.LoginAsync(loginDto)`
2. `LoginTableAuthService` queries `LoginTable` by email
3. Password validated against stored password
4. JWT token generated with user claims
5. Token returned to caller

---

## Property Mapping Details

### Patient Mapping
| Domain Property | DbModel Property | Notes |
|-----------------|------------------|-------|
| PatientId | PatientID | Case difference |
| Email | (from LoginTable) | Auth handled separately |
| BirthDate (DateTime) | BirthDate (DateOnly) | Type conversion |
| Gender (char) | Gender (string) | Type conversion |

### Doctor Mapping
| Domain Property | DbModel Property | Notes |
|-----------------|------------------|-------|
| DoctorId | DoctorID | Case difference |
| DepartmentId | DeptNo | Name difference |
| Experience | Work_Experience | Name difference |
| Salary (decimal) | MonthlySalary (double) | Type + name difference |
| ChargesPerVisit (decimal) | Charges_Per_Visit (double) | Type + name difference |
| Status (bool) | status (int) | Type conversion (1=active, 0=inactive) |
| ReputationIndex (float) | ReputeIndex (double) | Name + type difference |
| PatientsTreated | Patients_Treated | Name difference |

### Department Mapping
| Domain Property | DbModel Property | Notes |
|-----------------|------------------|-------|
| DepartmentId | DeptNo | Name difference |
| DeptName | DeptName | Same |
| Description | Description | Same |

### Appointment Mapping
| Domain Property | DbModel Property | Notes |
|-----------------|------------------|-------|
| AppointmentId | AppointID | Name difference |
| AppointmentDate | Date | Name difference |
| Status (string) | Appointment_Status (int) | Type conversion |
| IsFeedbackGiven (bool) | FeedbackStatus (int) | Type conversion |

### Embedded Data (TreatmentHistory & Bill)
In the scaffolded schema, TreatmentHistory and Bill data are embedded in the Appointment table:

| Domain Entity | Appointment Fields |
|--------------|-------------------|
| TreatmentHistory.Disease | Appointment.Disease |
| TreatmentHistory.Progress | Appointment.Progress |
| TreatmentHistory.Prescription | Appointment.Prescription |
| Bill.Amount | Appointment.Bill_Amount |
| Bill.IsPaid | Appointment.Bill_Status ("Paid"/"Unpaid") |

Specialized repositories (`TreatmentHistoryRepository`, `BillRepository`) handle this mapping.

---

## Where Each Component Lives

```
src/HospitalManagement.Infrastructure/
├── Data/
│   ├── Scaffolded/
│   │   ├── Context/
│   │   │   └── HospitalDbContext.cs      # Scaffolded context (DO NOT MODIFY)
│   │   └── DbModels/
│   │       ├── Appointment.cs            # Scaffolded models
│   │       ├── Department.cs             # (DO NOT MODIFY)
│   │       ├── Doctor.cs
│   │       ├── LoginTable.cs             # Used for authentication
│   │       ├── OtherStaff.cs
│   │       └── Patient.cs
│   └── HospitalDbContextFactory.cs       # Design-time factory
├── Mappings/
│   └── DbModelMappingProfile.cs          # AutoMapper Domain ↔ DbModel
├── Repositories/
│   ├── Repository.cs                     # Generic repository with mapping
│   ├── UnitOfWork.cs                     # Unit of work pattern
│   ├── TreatmentHistoryRepository.cs     # Specialized (embedded data)
│   └── BillRepository.cs                 # Specialized (embedded data)
├── Services/
│   ├── LoginTableAuthService.cs          # Authentication using LoginTable
│   ├── DapperService.cs                  # Raw SQL queries
│   └── IDapperService.cs
└── DependencyInjection.cs                # Service registration
```

---

## Dependency Injection Registration

```csharp
// In Infrastructure/DependencyInjection.cs
services.AddDbContext<HospitalDbContext>(options => ...);
services.AddAutoMapper(cfg => cfg.AddProfile<DbModelMappingProfile>(), ...);
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddTransient<IDapperService, DapperService>();
services.AddScoped<IAuthService, LoginTableAuthService>();  // Overrides Application layer registration
```

---

## Important Notes

### DO NOT Modify
- Scaffolded DbModels in `Data/Scaffolded/DbModels/`
- Scaffolded Context in `Data/Scaffolded/Context/`
- Domain entities (Domain layer)
- Application layer services/DTOs/interfaces

### Safe to Modify
- `DbModelMappingProfile.cs` - Add/update mappings as needed
- `LoginTableAuthService.cs` - Customize authentication logic
- `Repository.cs` - Extend functionality
- `DependencyInjection.cs` - Add new services
- Specialized repositories

### Security Note
The existing `LoginTable` stores passwords in plain text. For production environments, consider:
1. Adding password hashing to `LoginTableAuthService`
2. Migrating existing passwords to hashed versions
3. Using a secure hashing algorithm (e.g., BCrypt, Argon2)

### Re-scaffolding the Database
If the database schema changes, re-scaffold using:
```powershell
cd src\HospitalManagement.Infrastructure
dotnet ef dbcontext scaffold "YourConnectionString" Microsoft.EntityFrameworkCore.SqlServer `
    --output-dir Data/Scaffolded/DbModels `
    --context-dir Data/Scaffolded/Context `
    --context HospitalDbContext `
    --force
```

Then update `DbModelMappingProfile.cs` for any new/changed properties.

---

## Testing Considerations

The integration tests (`CustomWebApplicationFactory`) have been updated to:
1. Use only `HospitalDbContext` (no Identity context)
2. Seed test users directly into `LoginTable`
3. Seed test data using scaffolded DbModels

### Test User Credentials
| Email | Password | Type |
|-------|----------|------|
| admin@hospital.com | Admin@123 | Admin (3) |
| john.smith@hospital.com | Doctor@123 | Doctor (2) |
| james.wilson@example.com | Patient@123 | Patient (1) |

---

## Removed Components

The following ASP.NET Identity-related components have been removed:

| Component | Status |
|-----------|--------|
| `AppIdentityDbContext` | Deleted |
| `ApplicationUser` entity | No longer used for auth |
| `UserManager<ApplicationUser>` | Not registered |
| `RoleManager<IdentityRole>` | Not registered |
| Identity tables (AspNetUsers, AspNetRoles, etc.) | Not needed |

---

*Last Updated: January 8, 2026*
