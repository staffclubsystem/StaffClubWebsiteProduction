using Microsoft.AspNetCore.Mvc;
using Nop.Web.Framework.Components;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Components;

/// <summary>
/// Represents view component for verification MicrosoftAuthenticator
/// </summary>
public class MAVerificationViewComponent : NopViewComponent
{
    #region Fields

    #endregion

    #region Ctor

    public MAVerificationViewComponent()
    {

    }

    #endregion

    #region Methods

    /// <summary>
    ///  Invoke view component
    /// </summary>
    /// <param name="widgetZone">Widget zone name</param>
    /// <param name="additionalData">Additional data</param>
    /// <returns>View component result</returns>
    public IViewComponentResult Invoke(string widgetZone, object additionalData)
    {
        var model = new TokenModel();
        return View("~/Plugins/SSI.MultiFactorAuth.MicrosoftAuthenticator/Views/Customer/MAVefification.cshtml", model);
    }

    #endregion
}