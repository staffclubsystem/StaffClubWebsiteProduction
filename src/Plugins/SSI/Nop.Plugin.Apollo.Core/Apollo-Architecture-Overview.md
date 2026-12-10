# Apollo Architecture Overview

## Purpose

Apollo is an extensible business application framework built on top of nopCommerce.

Rather than developing independent plugins with duplicated functionality, Apollo provides a shared framework (Apollo Core) that supplies common services, infrastructure, utilities and business components that can be reused by multiple business applications.

## Architecture

```text
nopCommerce Platform
        │
        ▼
Nop.Plugin.Apollo.Core
        │
        ├── Shared Services
        ├── Shared Domain Models
        ├── Infrastructure
        ├── Settings
        ├── Utilities
        ├── Common Business Components
        └── nopCommerce Override Layer
                │
                ▼
        Apollo Business Modules
                │
                ├── Nop.Plugin.Apollo.Reservation
                ├── Nop.Plugin.Apollo.CompanyManagement
                ├── Nop.Plugin.Apollo.Materials
                ├── Nop.Plugin.Apollo.POS
                └── Future Modules
```

## Override Ownership Principle

A key architectural responsibility of Apollo Core is ownership of nopCommerce service overrides.

nopCommerce only allows a single implementation of a service or interface to be registered in the dependency injection container. As multiple Apollo modules may need to extend the same nopCommerce services, allowing individual plugins to directly override those services would create conflicts.

Apollo Core therefore acts as the central override orchestration layer.

```text
nopCommerce
      │
      ▼
Apollo Core Override Layer
      │
 ┌────┼────┬────┐
 ▼    ▼    ▼    ▼
Reservation
Company
POS
Materials
```

Individual Apollo modules should contribute functionality through Apollo Core extension points rather than directly replacing shared nopCommerce services.

Benefits include:

- Prevents plugin conflicts
- Allows multiple Apollo modules to coexist
- Centralises nopCommerce upgrade impacts
- Reduces duplicate code
- Provides a stable extension framework
- Simplifies long-term maintenance

## Layer Responsibilities

### nopCommerce Platform
Provides the underlying eCommerce and application framework including:

- Customers
- Products
- Orders
- Security
- Roles and permissions
- Multi-store support
- MVC framework
- Plugin architecture

### Apollo Core
Provides reusable framework capabilities including:

- Shared services
- Shared domain models
- Utility functions
- Configuration management
- Dependency registration
- Theme and UI support
- Cross-module functionality
- nopCommerce override ownership

Apollo Core has four primary responsibilities:

1. Shared Domain Objects
2. Shared Services
3. Shared UI Components
4. nopCommerce Override Layer

### Apollo Business Modules
Business applications that leverage Apollo Core.

Each module focuses on a specific business capability while reusing the common functionality supplied by Apollo Core.

## Current Modules

| Module | Description |
|----------|----------|
| Apollo Core | Shared framework, infrastructure and override orchestration |
| Apollo Reservation | Reservation, booking, accommodation, appointment and rental management |

## Roadmap

Potential future modules include:

- Company Management
- Materials Management
- Point of Sale
- Event Management
- Asset Management
- Industry-specific customer solutions

## Design Principles

- Reuse before duplication
- Modular architecture
- Shared infrastructure
- Centralised override ownership
- Consistent user experience
- Customer-project extensibility
- Leverage nopCommerce standards wherever possible