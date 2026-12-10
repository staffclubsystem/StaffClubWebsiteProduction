using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Models;

public record GenericAttributeSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Search.KeyGroup")]
    public string SearchKeyGroup { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Search.Key")]
    public string SearchKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Search.EntityId")]
    public int? SearchEntityId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Search.StoreId")]
    public int? SearchStoreId { get; set; }
}

public record GenericAttributeListModel : BasePagedListModel<GenericAttributeModel>
{
}

public record GenericAttributeModel : BaseNopEntityModel
{
    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.EntityId")]
    public int EntityId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.KeyGroup")]
    public string KeyGroup { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.Key")]
    public string Key { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.Value")]
    public string Value { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.StoreId")]
    public int StoreId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GenericAttributes.Fields.CreatedOrUpdatedDateUTC")]
    public DateTime? CreatedOrUpdatedDateUTC { get; set; }
}
