using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Controllers;

/// <summary>
/// Public family registration endpoints for the Family Member selector.
/// </summary>
[AutoValidateAntiforgeryToken]
public class FamilyRegistrationController : Controller
{
    protected readonly IFamilyRegistrationService _familyRegistrationService;

    public FamilyRegistrationController(IFamilyRegistrationService familyRegistrationService)
    {
        _familyRegistrationService = familyRegistrationService;
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> AddChild(string name, string sex, int day, int month, int year)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { error = "Name is required." });

        if (day < 1 || month < 1 || month > 12 || year < 1900)
            return Json(new { error = "Date of birth is required." });

        DateTime birthDate;
        try
        {
            birthDate = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);
        }
        catch
        {
            return Json(new { error = "Date of birth is invalid." });
        }

        var line = await _familyRegistrationService.BuildChildLineAsync(name, sex, birthDate);
        return Json(new { line });
    }

    [HttpGet]
    public virtual async Task<IActionResult> AddMe()
    {
        var name = await _familyRegistrationService.GetCurrentCustomerDisplayNameAsync();
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { error = "Please sign in to use Add Me." });

        return Json(new { name });
    }
}
