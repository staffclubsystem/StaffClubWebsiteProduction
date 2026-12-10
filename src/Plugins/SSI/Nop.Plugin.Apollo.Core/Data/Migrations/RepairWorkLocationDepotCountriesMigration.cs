using FluentMigrator;
using Nop.Core.Domain.Directory;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Infrastructure;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Re-applies work-location depot country ISO codes and shipping flags.
/// Needed when an earlier depot migration was marked applied but Country rows were later overwritten
/// (e.g. client Dev DB restore) without reserved NumericIsoCode 9901–9906.
/// </summary>
[NopMigration("2026/09/09 12:05:00", "Apollo Core - repair work location depot countries", MigrationProcessType.Update)]
public class RepairWorkLocationDepotCountriesMigration : MigrationBase
{
    private readonly IRepository<Country> _countryRepository;

    public RepairWorkLocationDepotCountriesMigration(IRepository<Country> countryRepository)
    {
        _countryRepository = countryRepository;
    }

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var countryTable = NameCompatibilityManager.GetTableName(typeof(Country));
        if (!Schema.Table(countryTable).Exists())
            return;

        var countries = _countryRepository.Table.ToList();
        var depotCountryIds = new HashSet<int>();

        foreach (var depot in WorkLocationDepotDefaults.Depots)
        {
            var country = countries.FirstOrDefault(c =>
                string.Equals(c.Name, depot.Name, StringComparison.OrdinalIgnoreCase) ||
                c.NumericIsoCode == depot.NumericIsoCode);

            if (country == null)
            {
                country = new Country
                {
                    Name = depot.Name,
                    TwoLetterIsoCode = depot.TwoLetterIsoCode,
                    ThreeLetterIsoCode = depot.ThreeLetterIsoCode,
                    NumericIsoCode = depot.NumericIsoCode,
                    AllowsBilling = false,
                    AllowsShipping = true,
                    SubjectToVat = false,
                    Published = true,
                    DisplayOrder = depot.DisplayOrder,
                    LimitedToStores = false
                };

                _countryRepository.Insert(country, publishEvent: false);
                countries.Add(country);
            }
            else
            {
                country.Name = depot.Name;
                country.TwoLetterIsoCode = depot.TwoLetterIsoCode;
                country.ThreeLetterIsoCode = depot.ThreeLetterIsoCode;
                country.NumericIsoCode = depot.NumericIsoCode;
                country.AllowsBilling = false;
                country.AllowsShipping = true;
                country.Published = true;
                country.DisplayOrder = depot.DisplayOrder;
                country.LimitedToStores = false;

                _countryRepository.Update(country, publishEvent: false);
            }

            depotCountryIds.Add(country.Id);
        }

        foreach (var country in countries)
        {
            if (IsWorkLocationDepot(country, depotCountryIds))
                continue;

            if (!country.AllowsShipping)
                continue;

            country.AllowsShipping = false;
            _countryRepository.Update(country, publishEvent: false);
        }
    }

    public override void Down()
    {
        // Do not delete or revert Country rows — other plugins and orders may reference them.
    }

    private static bool IsWorkLocationDepot(Country country, ISet<int> seededDepotIds)
    {
        if (seededDepotIds.Contains(country.Id))
            return true;

        if (WorkLocationDepotDefaults.IsDepotName(country.Name))
            return true;

        return WorkLocationDepotDefaults.IsReservedDepotNumericIsoCode(country.NumericIsoCode);
    }
}
