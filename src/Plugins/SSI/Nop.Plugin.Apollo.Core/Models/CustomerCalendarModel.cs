using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.Core.Models;

public record CustomerCalendarModel : BaseNopModel
{
    public CustomerCalendarModel()
    {

    }

    public int EventId { get; set; }

}
