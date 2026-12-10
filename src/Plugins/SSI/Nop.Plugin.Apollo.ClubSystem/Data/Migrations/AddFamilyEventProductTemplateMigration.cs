using FluentMigrator;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Migrations;

[NopMigration("2026-08-12 12:00:01", "Apollo.ClubSystem Family Event product template", MigrationProcessType.Update)]
public class AddFamilyEventProductTemplateMigration : MigrationBase
{
    #region Fields

    protected readonly IRepository<ProductTemplate> _productTemplateRepository;

    #endregion

    #region Ctor

    public AddFamilyEventProductTemplateMigration(IRepository<ProductTemplate> productTemplateRepository)
    {
        _productTemplateRepository = productTemplateRepository;
    }

    #endregion

    #region Methods

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var tableName = NameCompatibilityManager.GetTableName(typeof(ProductTemplate));
        if (!Schema.Table(tableName).Exists())
            return;

        if (_productTemplateRepository.Table.Any(pt => pt.ViewPath == FamilyRegistrationDefaults.FamilyEventViewPath))
            return;

        Insert.IntoTable(tableName).Row(new
        {
            Name = FamilyRegistrationDefaults.FamilyEventTemplateName,
            ViewPath = FamilyRegistrationDefaults.FamilyEventViewPath,
            DisplayOrder = 50,
            // Simple products only — ignore grouped
            IgnoredProductTypes = ((int)ProductType.GroupedProduct).ToString()
        });
    }

    public override void Down()
    {
        // nothing: removing the template would detach products already using it
    }

    #endregion
}
