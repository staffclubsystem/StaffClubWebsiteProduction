using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Areas.Admin.Models.Messages;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Models;

public record ApolloCampaignModel : CampaignModel
{
    public ApolloCampaignModel()
    {
        AvailableMessageTemplates = new List<SelectListItem>();
        AvailableProducts = new List<SelectListItem>();
        SelectedProductIds = new List<int>();
        CampaignCss = string.Empty;
    }

    public int MessageTemplateId { get; set; }
    public IList<SelectListItem> AvailableMessageTemplates { get; set; }

    public IList<int> SelectedProductIds { get; set; }
    public IList<SelectListItem> AvailableProducts { get; set; }

    public string CampaignCss { get; set; }
}
