# Nop.Plugin.Apollo.ClubSystem

**nopCommerce Version:** 4.90  
**Visibility:** Private  
**Organisation:** staffclubsystem / Select Systems International

## Overview

`Nop.Plugin.Apollo.ClubSystem` is a specialized, customer-specific plugin built for nopCommerce v4.90. It provides the core application logic to manage Club Services, Systems, and Functions, acting as the primary functional driver for the Staff Club Website Update project.

For full plugin documentation, see **[ApolloStaffClub.md](ApolloStaffClub.md)**.

## Project Structure

```
Nop.Plugin.Apollo.ClubSystem/
├── Nop.Plugin.Apollo.ClubSystem.csproj   # Visual Studio project (Microsoft.NET.Sdk)
├── ApolloClubSystemPlugin.cs             # Plugin entry point and lifecycle manager
├── Controllers/                         # Administrative and public controllers
├── Data/                                # Schema migrations and data access logic
├── Factories/                           # Model mapping and preparation factories
├── Infrastructure/                      # Settings, DI registration, and routing
├── Models/                              # View models for configuration and management
├── Services/                            # Core service interfaces and implementations
├── ViewEngine/                          # Custom theme view engine expander
├── Views/                               # Configuration and management Razor views
├── ApolloStaffClub.md                   # Full plugin reference documentation
├── ApolloStaffClub-Services.md          # Services folder function reference
├── ApolloCore.md                        # Apollo Core shared kernel reference
├── ApolloCore-Services.md               # Apollo Core services function reference
└── README.md
```

## Dependencies

- **nopCommerce 4.90**
- **.NET 9.0** (`net9.0`)
- **Nop.Plugin.Apollo.Core** (SSI Shared Kernel)
- **iTextSharp.LGPLv2.Core** (v3.7.4)

## Customer Projects Using This Plugin

| Customer Project | Repository |
|---|---|
| Staff Club Website Update | `staffclubsystem/StaffClubWebsiteSystem` |

## Getting Started

Clone this repository alongside the nopCommerce source code and reference it in the relevant Customer Project solution (`staffclubsystem.sln`).

```bash
git clone https://github.com/staffclubsystem/Nop.Plugin.Apollo.ClubSystem.git
```

## Documentation

### Apollo Staff Club Plugin

- [ApolloStaffClub.md](ApolloStaffClub.md) — Full plugin reference: structure, services, settings, theme support, and dependencies.
- [ApolloStaffClub-Services.md](ApolloStaffClub-Services.md) — Complete function reference for all classes in the `Services/` folder, organised by key service.

### Apollo Core (Shared Kernel)

- [ApolloCore.md](ApolloCore.md) — Full reference for the Apollo Core shared kernel: architecture, services, settings, and dependencies.
- [ApolloCore-Services.md](ApolloCore-Services.md) — Complete function reference for all classes in the Apollo Core `Services/` folder, organised by key service.

## Licence

Private — Select Systems International. All rights reserved.
