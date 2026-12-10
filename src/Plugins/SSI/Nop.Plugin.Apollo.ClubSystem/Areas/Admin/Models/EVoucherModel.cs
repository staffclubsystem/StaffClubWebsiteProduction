using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

public partial record EVoucherModel : BaseNopEntityModel
{
    public string SupplierOrder { get; set; }

    public int StatusId { get; set; }

    public string StatusName { get; set; }

    public string Sku { get; set; }

    public string BarCode { get; set; }

    public string Link { get; set; }

    public bool LinkEditable { get; set; }

    public int OrderId { get; set; }

    public bool OrderIdEditable { get; set; }

    /// <summary>
    /// True when row can be selected for Update selected (link fill and/or OrderId assign).
    /// </summary>
    public bool Selectable { get; set; }

    public DateTime CreatedOn { get; set; }

    public bool Selected { get; set; }
}

public partial record EVoucherUpdateModel : BaseNopModel
{
    public int Id { get; set; }

    public string Link { get; set; }

    public int OrderId { get; set; }

    public bool Selected { get; set; }
}
