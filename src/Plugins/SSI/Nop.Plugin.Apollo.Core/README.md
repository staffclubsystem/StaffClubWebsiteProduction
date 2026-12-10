# Nop.Plugin.Apollo.Core

**nopCommerce Version:** 4.9  
**Visibility:** Private  
**Organisation:** Select Systems International

## Overview

`Nop.Plugin.Apollo.Core` is the foundational plugin for the Apollo plugin suite, built for nopCommerce v4.9. It provides shared infrastructure, services, and utilities consumed by other Apollo plugins and customer project solutions.

Unlike a standard nopCommerce payment or shipping plugin, Apollo Core provides shared framework services, common components, and reusable business functionality for other Apollo business plugins.

For full plugin documentation, see **[ApolloCore.md](ApolloCore.md)**.

## Apollo Plugin Ecosystem

Apollo Core serves as the foundation for business-oriented Apollo plugins.

| Plugin | Purpose |
|---|---|
| Nop.Plugin.Apollo.Core | Shared framework, services, infrastructure and utilities |
| Nop.Plugin.Apollo.Reservation | Reservation, booking, rental and appointment management |

Additional Apollo plugins may be developed over time and will leverage the common services provided by Apollo Core.

## Apollo Plugin Ecosystem

Apollo Core serves as the foundation for business-oriented Apollo plugins.

| Plugin | Purpose |
|---|---|
| Nop.Plugin.Apollo.Core | Shared framework, services, infrastructure and utilities |
| Nop.Plugin.Apollo.Reservation | Reservation, booking, rental and appointment management |

Additional Apollo plugins may be developed over time and will leverage the common services provided by Apollo Core.

## Project Structure

```text
Nop.Plugin.Apollo.Core/
├── Nop.Plugin.Apollo.Core.csproj   # Visual Studio project (Microsoft.NET.Sdk)
├── ApolloCorePlugin.cs              # Plugin entry point
├── Infrastructure/                  # DI registration and startup
├── Services/                        # Shared service interfaces and implementations
├── Domain/                          # Shared domain models
├── ApolloCore.md                    # Full plugin reference documentation
├── ApolloCore-Services.md           # Services folder function reference
└── README.md

## Dependencies

- nopCommerce 4.9
- .NET 9.0 (`net9.0`)
- iTextSharp.LGPLv2.Core 3.7.4
- QRCoder 1.4.1
- System.Drawing.Common 5.0.0

## Custom Projects Using This Plugin

| Custom Project | Repository |
|---|---|
| Staff Club Website Update | `SelectSystemsInternational/CP.StaffClub.WebsiteUpdate` |

## Getting Started

Clone this repository alongside the nopCommerce source and reference it in the relevant Customer Project solution (`.sln`).

```bash
git clone https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core.git
```

## Project Build

This plugin is currently used by the Staff Club Website Update project and should be cloned alongside the nopCommerce 4.9 source before building the custom project solution.

## Documentation

- [ApolloCore.md](ApolloCore.md) — Full plugin reference: structure, services, settings, theme support, and dependencies.
- [ApolloCore-Services.md](ApolloCore-Services.md) — Complete function reference for all classes in the `Services/` folder, organised by key service.

## Licence

Private — Select Systems International. All rights reserved.