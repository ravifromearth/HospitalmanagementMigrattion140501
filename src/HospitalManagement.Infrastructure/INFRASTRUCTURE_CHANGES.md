# Infrastructure Layer Changes Documentation

## Overview

This document describes the changes made to the Infrastructure layer to use the scaffolded DbContext and DbModels instead of the manually-created ApplicationDbContext.

---

## Why These Changes Were Made

### Problem
The original `ApplicationDbContext` was manually created with entity configurations that did not match the actual database schema. This caused synchronization issues between the EF Core model and the database.

### Solution
Use database-first approach by:
1. Using the scaffolded `HospitalDbContext` generated from the existing database
2. Using scaffolded `DbModels` that accurately represent database tables
3. Creating AutoMapper mappings to translate between Domain entities and DbModels
4. Separating ASP.NET Identity into its own context (`AppIdentityDbContext`)

---

## What Changed

### Files Deleted
| File | Reason |
|------|--------|
| `Data/ApplicationDbContext.cs` | Replaced by scaffolded `HospitalDbContext` |
| `Data/ApplicationDbContextFactory.cs` | Replaced by `HospitalDbContextFactory` |

### Files Created
| File | Purpose |
|------|---------|
| `Mappings/DbModelMappingProfile.cs` | AutoMapper profile for Domain Entity ↔ DbModel translation |
| `Data/HospitalDbContextFactory.cs` | Design-time factory for scaffolded context |
| `Data/Identity/IdentityDbContext.cs` | Separate context for ASP.NET Identity |
| `Repositories/TreatmentHistoryRepository.cs` | Specialized repository (data embedded in Appointment) |
| `Repositories/BillRepository.cs` | Specialized repository (data embedded in Appointment) |

### Files Modified
| File | Changes |
|------|---------|
| `DependencyInjection.cs` | Register HospitalDbContext, AppIdentityDbContext, AutoMapper |
| `Repositories/Repository.cs` | Use HospitalDbContext with AutoMapper for translation |
| `Repositories/UnitOfWork.cs` | Use HospitalDbContext and typed repositories |
| `HospitalManagement.Infrastructure.csproj` | Added AutoMapper packages |

---

## How It Works

### Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                     APPLICATION LAYER                           │
│  (Uses Domain Entities - No changes required)                   │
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
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │                  AppIdentityDbContext                    │   │
│  │              (ASP.NET Identity Tables)                   │   │
│  └─────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                        DATABASE                                 │
│  (Existing schema - unchanged)                                  │
└─────────────────────────────────────────────────────────────────┘
```

### Data Flow

#### Read Operations
1. Application layer calls `IRepository<Patient>.GetAll()`
2. Repository queries `HospitalDbContext.Patients` (DbModels.Patient)
3. AutoMapper projects DbModels.Patient → Domain.Patient
4. Application receives Domain.Patient entities

#### Write Operations
1. Application layer calls `IRepository<Patient>.AddAsync(domainPatient)`
2. AutoMapper maps Domain.Patient → DbModels.Patient
3. Repository adds DbModels.Patient to HospitalDbContext
4. `UnitOfWork.SaveChangesAsync()` persists changes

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
│   ├── Identity/
│   │   └── IdentityDbContext.cs          # ASP.NET Identity
│   ├── Scaffolded/
│   │   ├── Context/
│   │   │   └── HospitalDbContext.cs      # Scaffolded context (DO NOT MODIFY)
│   │   └── DbModels/
│   │       ├── Appointment.cs            # Scaffolded models
│   │       ├── Department.cs             # (DO NOT MODIFY)
│   │       ├── Doctor.cs
│   │       ├── LoginTable.cs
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
│   ├── DapperService.cs                  # Raw SQL queries
│   └── IDapperService.cs
└── DependencyInjection.cs                # Service registration
```

---

## Dependency Injection Registration

```csharp
// In DependencyInjection.cs
services.AddDbContext<HospitalDbContext>(options => ...);      // Business entities
services.AddDbContext<AppIdentityDbContext>(options => ...);   // Identity
services.AddAutoMapper(cfg => cfg.AddProfile<DbModelMappingProfile>(), ...);
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddTransient<IDapperService, DapperService>();
```

---

## Important Notes

### DO NOT Modify
- Scaffolded DbModels in `Data/Scaffolded/DbModels/`
- Scaffolded Context in `Data/Scaffolded/Context/`
- Domain entities (Domain layer)
- Application layer services/DTOs

### Safe to Modify
- `DbModelMappingProfile.cs` - Add/update mappings as needed
- `Repository.cs` - Extend functionality
- `DependencyInjection.cs` - Add new services
- Specialized repositories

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
1. Use `AppIdentityDbContext` for Identity operations
2. Use `HospitalDbContext` for business entity operations
3. Seed test data using scaffolded DbModels

---

## Migration Path

### Future Options
1. **Keep current setup**: Continue using scaffolded DbModels with AutoMapper translation
2. **Add EF Migrations**: If you want to manage schema changes via EF Core, create migrations from HospitalDbContext
3. **Unify Identity**: Migrate from ASP.NET Identity to using LoginTable for authentication

---

*Last Updated: January 8, 2026*

