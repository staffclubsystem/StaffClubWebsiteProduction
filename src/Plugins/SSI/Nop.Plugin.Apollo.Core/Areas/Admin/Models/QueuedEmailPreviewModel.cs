namespace Nop.Plugin.Apollo.Core.Areas.Admin.Models;

public class QueuedEmailPreviewModel
{
    public int Id { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string From { get; set; } = string.Empty;

    public string To { get; set; } = string.Empty;
}
