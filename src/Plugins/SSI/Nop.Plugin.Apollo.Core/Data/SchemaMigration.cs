using System.Runtime.Intrinsics.X86;
using Nop.Core;
using Nop.Data.Extensions;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Services.Stores;

namespace Nop.Plugin.Apollo.Core.Data;

[NopMigration("2025/11/05 00:00:00", "Apollo.Core base schema", MigrationProcessType.Installation)]
public class SchemaMigration : FluentMigrator.Migration
{
    protected IMigrationManager _migrationManager;
    protected ISettingService _settingService;
    protected IStoreService _storeService;
    protected IStoreContext _storeContext;
    protected IProductTypeExtensionsService _productTypeExtensionsService;

    public SchemaMigration(IMigrationManager migrationManager,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        IProductTypeExtensionsService productTypeExtensionsService)
    {
        _migrationManager = migrationManager;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    public override void Up()
    {
        try
        {
            // Try to create database tables
            if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductAvailability))).Exists())
                Create.TableFor<ProductAvailability>();
            else
            {
                var productAvailabilityTableName = NameCompatibilityManager.GetTableName(typeof(ProductAvailability));

                if (Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductAvailability))).Exists())
                {


                }
            }

            if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductOrderMapping))).Exists())
                Create.TableFor<ProductOrderMapping>();
            else
            {
                // No Migration Required
            }

            if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductTypeExtension))).Exists())
                Create.TableFor<ProductTypeExtension>();
            else
            {

            }

            if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ComplexProductSelectionHandoff))).Exists())
                Create.TableFor<ComplexProductSelectionHandoff>();
        }
        catch
        {
            // The Database Files may still exist if not deleted from last uninstall 
        }
    }

    public override void Down()
    {

        var apolloCoreSettings = _settingService.LoadSettingAsync<ApolloCoreSettings>().GetAwaiter().GetResult();

        if (apolloCoreSettings != null && apolloCoreSettings.DeleteTablesOnUninstall)
        {
            // Tables could be in use by other plugins so do not delete if that is the case
            if (!_productTypeExtensionsService.CheckTableAccess())
            { 
                if (Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductAvailability))).Exists())
                    Delete.Table(NameCompatibilityManager.GetTableName(typeof(ProductAvailability)));

                if (Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductOrderMapping))).Exists())
                    Delete.Table(NameCompatibilityManager.GetTableName(typeof(ProductOrderMapping)));
 
                if (Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ProductTypeExtension))).Exists())
                    Delete.Table(NameCompatibilityManager.GetTableName(typeof(ProductTypeExtension)));

                if (Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ComplexProductSelectionHandoff))).Exists())
                    Delete.Table(NameCompatibilityManager.GetTableName(typeof(ComplexProductSelectionHandoff)));
            }
        }

        if (apolloCoreSettings != null && apolloCoreSettings.DeleteConfigurationDataOnUninstall)
            _settingService.DeleteSettingAsync<ApolloCoreSettings>().GetAwaiter().GetResult();
    }
}