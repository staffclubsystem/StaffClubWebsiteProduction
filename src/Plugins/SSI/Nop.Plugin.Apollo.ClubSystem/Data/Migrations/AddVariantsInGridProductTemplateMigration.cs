using FluentMigrator;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Migrations;

[NopMigration("2026-07-31 12:00:01", "Apollo.ClubSystem Variants in Grid product template Or MultiTicket", MigrationProcessType.Update)]
public class AddVariantsInGridProductTemplateMigration : MigrationBase
{
    #region Fields

    protected readonly IRepository<ProductTemplate> _productTemplateRepository;

    #endregion

    #region Ctor

    public AddVariantsInGridProductTemplateMigration(IRepository<ProductTemplate> productTemplateRepository)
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

        if (_productTemplateRepository.Table.Any(pt => pt.ViewPath == "ProductTemplate.VariantsInGridOrMultiTicket"))
            return;

        Insert.IntoTable(tableName).Row(new
        {
            Name = "Variants in Grid Or MultiTicket",
            ViewPath = "ProductTemplate.VariantsInGridOrMultiTicket",
            DisplayOrder = 1,
            IgnoredProductTypes = ((int)ProductType.SimpleProduct).ToString()
        });
    }

    public override void Down()
    {
        //nothing: removing the template would detach products already using it
    }

    #endregion
}
