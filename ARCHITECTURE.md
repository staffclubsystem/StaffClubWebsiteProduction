# Technical Architecture & Implementation Guide

**Project:** Staff Club Website Update  
**Client:** Staff Club Systems  
**Development Partner:** Select Systems International  
**Core Framework:** nopCommerce v4.9.4 (.NET 8.0) [1] [2]

---

## 1. Architectural Philosophy

The architecture of the **Staff Club Website System** adheres to a **Strictly Decoupled Plugin-Based Architecture** [3]. The core engine (nopCommerce) remains entirely untouched. This design choice guarantees:
- **Seamless Upgrade Paths:** Core platform security patches and updates (e.g., minor versions of v4.9) can be applied without breaking custom logic [1].
- **Independent Module Lifecycles:** Each plugin (e.g., ticketing, POS, appointments) has its own repository and can be developed, tested, and versioned independently.
- **High Maintainability:** Clear boundaries of concern make debugging and feature additions highly localized.

---

## 2. Directory & Namespace Structure

When fully assembled in a local workspace, the folder structure aligns with standard nopCommerce development patterns [3]:

```
/staffclub.org.au/                           # Core Solution Directory (Platform Repo)
├── staffclubsystem.sln                      # Visual Studio Solution File
├── /src/
│   ├── /nopCommerce Solution/
│   │   ├── Nop.Core/                        # Solution Core Library
│   │   ├── Nop.Services/                    # Services Core Library
│   │   ├── Nop.Data/                        # Data Core Library
│   │   └── Plugins/                         # Development Plugins
│   ├── /Presentation/
│   │   ├── Nop.Web/                         # Main Web Project (Executable Entry Point)
│   │   └── Nop.Framework/                   # Main Web Framework
│   └── /Runtime Plugins/                    # Runtime Plugins Directory
│       ├── /SSI.Apollo.Core/                # Foundational Apollo Services (SSI Repo)
│       ├── /SSI.Plugin.Apollo.XXX/          # Apollo System Plugins (SSI Repo)
│       ├── /SSI.Plugin.Misc.XXX/            # Miscellaneous Modules (SSI Repo)
│       ├── /SSI.Plugin.Payments.XXX/        # Payment Modules (SSI Repo)
│       └── /SSI.Plugin.Shipping.XXX/        # Shipping Modules (SSI Repo)
```

### Namespace Conventions
All custom projects follow strict naming conventions to align with nopCommerce's discovery engine:
- **Core Platform:** `Nop.Core`, `Nop.Services`, `Nop.Data`
- **Select Systems Apollo Core:** `SSI.Apollo.Core`
- **Select Systems Apollo Plugins:** `SSI.Plugin.Apollo.{ModuleName}`
- **Select Systems Miscellaneous Plugins:** `SSI.Plugin.Misc.{ModuleName}`
- **Select Systems Payment Integrations:** `SSI.Plugin.Payments.{GatewayName}`
- **Select Systems Shipping Integrations:** `SSI.Plugin.Shipping.{ProviderName}`

---

## 3. Dependency Graph & Injection Flow

Custom plugins do not reference each other directly. Instead, they interact via the shared **`Nop.Plugin.Apollo.Core`** layer or standard nopCommerce services using dependency injection [3] [4].

```
┌────────────────────────────────────────────────────────┐
│                      Nop.Web                           │
└───────────┬───────────────────────────────┬────────────┘
            │ (Discovers & Loads)           │
            ▼                               ▼
┌────────────────────────┐      ┌────────────────────────┐
│  SSI.Plugin.Apollo.POS │      │SSI.Plugin.Apollo.Tickets│
└───────────┬────────────┘      └───────────┬────────────┘
            │                               │
            │ (References)                  │ (References)
            ▼                               ▼
┌────────────────────────────────────────────────────────┐
│                   SSI.Apollo.Core                      │
└───────────────────────────┬────────────────────────────┘
                            │ (References)
                            ▼
┌────────────────────────────────────────────────────────┐
│                   Nop.Core / Services                  │
└────────────────────────────────────────────────────────┘
```

### Key Components

| Component | Description | Responsibility |
|---|---|---|
| **`Nop.Web`** | Execution Host | Boots up the ASP.NET Core host, scans the `/Runtime Plugins` directory, and loads assemblies dynamically [1] [3]. |
| **`SSI.Apollo.Core`** | Shared Kernel | Implements shared interfaces, base domain models, common data access patterns, and foundational business logic [4]. |
| **`SSI.Plugin.Apollo.ClubSystem`** | Club Services | Customer-specific plugin allowing management of Club Services, Systems and Functions (e.g., membership/group actions) [5]. |
| **`SSI.Plugin.Apollo.*`** | Domain Features | Custom template features such as local POS terminal management, ticket barcodes, and appointment calendars. |

---

## 4. Development Workflow

To add or update a feature:

1. **Locate the Repository:** Identify the repository under `SelectSystemsInternational` corresponding to the target plugin.
2. **Local Checkout:** Clone the plugin repository into your local `/Plugins/` directory.
3. **Reference in Solution:** Open `staffclub.sln` and add the plugin project [2].
4. **Develop & Build:** Build the project. The output directory is automatically configured to copy the compiled plugin DLLs and views to `/Presentation/Nop.Web/Plugins/{PluginName}/` [3].
5. **Commit & Push:** Commit changes directly back to the specific plugin repository.

---

## 5. References

- [1] [nopCommerce Official Documentation](https://docs.nopcommerce.com/) - Developer guides and architecture overviews.
- [2] [Visual Studio Solutions and Projects](https://learn.microsoft.com/en-us/visualstudio/ide/solutions-and-projects-in-visual-studio) - Official guide on project references.
- [3] [nopCommerce Plugin Development Guide](https://docs.nopcommerce.com/en/developer/plugins/how-to-write-plugin-4.90.html) - Standards for building plugins on v4.90.
- [4] [Select Systems International Apollo Core Repo](https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core) - Foundational project reference.
- [5] [Apollo Club System Repository](https://github.com/staffclubsystem/Nop.Plugin.Apollo.ClubSystem) - Customer-specific Club Services module.

---

*Document Compiled by Manus AI for Staff Club Systems and Select Systems International.*
