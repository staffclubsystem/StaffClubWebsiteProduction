using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Apollo.ClubSystem.Components;

/// <summary>
/// Storefront Family Member selector for FamilyEvents products.
/// </summary>
public class FamilyMemberSelectorViewComponent : NopViewComponent
{
    protected readonly IFamilyEventProductService _familyEventProductService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly ISettingService _settingService;

    public FamilyMemberSelectorViewComponent(
        IFamilyEventProductService familyEventProductService,
        ILocalizationService localizationService,
        IProductAttributeService productAttributeService,
        ISettingService settingService)
    {
        _familyEventProductService = familyEventProductService;
        _localizationService = localizationService;
        _productAttributeService = productAttributeService;
        _settingService = settingService;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var productId = 0;
        if (additionalData is ProductDetailsModel productDetails)
            productId = productDetails.Id;
        else if (additionalData is int id)
            productId = id;

        if (productId <= 0 || !await _familyEventProductService.IsFamilyEventProductAsync(productId))
            return Content(string.Empty);

        var settings = await _settingService.LoadSettingAsync<FamilyRegistrationSettings>();
        var attributeInputId = await ResolveFamilyBookingAttributeInputIdAsync(productId);
        if (string.IsNullOrEmpty(attributeInputId))
            return Content(string.Empty);

        var currentYear = DateTime.UtcNow.Year;
        var years = new List<int>();
        for (var year = currentYear; year >= currentYear - settings.ChildCutoffYears; year--)
            years.Add(year);

        var model = new FamilyMemberSelectorModel
        {
            ProductId = productId,
            AttributeInputId = attributeInputId,
            ChildCutoffYears = settings.ChildCutoffYears,
            DobYears = years,
            AdultLabel = await _localizationService.GetResourceAsync("FamilyMember.Adult"),
            ChildLabel = await _localizationService.GetResourceAsync("FamilyMember.Child"),
            NameLabel = await _localizationService.GetResourceAsync("FamilyMember.Name"),
            DobLabel = await _localizationService.GetResourceAsync("FamilyMember.DOB"),
            GenderMaleLabel = await _localizationService.GetResourceAsync("FamilyMember.GenderMale"),
            GenderFemaleLabel = await _localizationService.GetResourceAsync("FamilyMember.GenderFemale"),
            AddLabel = await _localizationService.GetResourceAsync("FamilyMember.Add"),
            AddMeLabel = await _localizationService.GetResourceAsync("FamilyMember.AddMe"),
            ResetLabel = await _localizationService.GetResourceAsync("FamilyMember.Reset"),
            AdultFormat = await _localizationService.GetResourceAsync("FamilyMember.AdultFormat"),
            SectionTitle = await _localizationService.GetResourceAsync("FamilyMember.SectionTitle"),
            SectionHint = await _localizationService.GetResourceAsync("FamilyMember.SectionHint"),
            TypeLabel = await _localizationService.GetResourceAsync("FamilyMember.TypeLabel"),
            GenderLabel = await _localizationService.GetResourceAsync("FamilyMember.GenderLabel"),
            ListTitle = await _localizationService.GetResourceAsync("FamilyMember.ListTitle"),
            ListEmpty = await _localizationService.GetResourceAsync("FamilyMember.ListEmpty")
        };

        return View("~/Plugins/SSI.Apollo.ClubSystem/Views/Shared/Components/FamilyMemberSelector/Default.cshtml", model);
    }

    private async Task<string> ResolveFamilyBookingAttributeInputIdAsync(int productId)
    {
        var mappings = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(productId);
        foreach (var mapping in mappings)
        {
            var attribute = await _productAttributeService.GetProductAttributeByIdAsync(mapping.ProductAttributeId);
            if (attribute == null)
                continue;

            if (!string.Equals(attribute.Name, FamilyRegistrationDefaults.FamilyBookingAttributeName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (mapping.AttributeControlType != AttributeControlType.MultilineTextbox &&
                mapping.AttributeControlType != AttributeControlType.TextBox)
                continue;

            return $"product_attribute_{mapping.Id}";
        }

        return string.Empty;
    }
}

/// <summary>
/// View model for the Family Member selector widget.
/// </summary>
public class FamilyMemberSelectorModel
{
    public int ProductId { get; set; }

    public string AttributeInputId { get; set; } = string.Empty;

    public int ChildCutoffYears { get; set; }

    public IList<int> DobYears { get; set; } = new List<int>();

    public string AdultLabel { get; set; } = "Adult";

    public string ChildLabel { get; set; } = "Child";

    public string NameLabel { get; set; } = "Full Name:";

    public string DobLabel { get; set; } = "Date of Birth:";

    public string GenderMaleLabel { get; set; } = "Boy";

    public string GenderFemaleLabel { get; set; } = "Girl";

    public string AddLabel { get; set; } = "Add Name";

    public string AddMeLabel { get; set; } = "Add Me";

    public string ResetLabel { get; set; } = "Reset list";

    public string AdultFormat { get; set; } = "Adult: {0}";

    public string SectionTitle { get; set; } = "Who is attending?";

    public string SectionHint { get; set; } = "Add each adult and child coming to the party.";

    public string TypeLabel { get; set; } = "Attendee type";

    public string GenderLabel { get; set; } = "Gender";

    public string ListTitle { get; set; } = "Attendees";

    public string ListEmpty { get; set; } = "No attendees added yet.";
}
