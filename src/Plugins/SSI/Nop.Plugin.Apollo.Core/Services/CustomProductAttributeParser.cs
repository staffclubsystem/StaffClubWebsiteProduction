using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Core.Infrastructure;

using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Product attribute parser
/// </summary>
public partial class CustomProductAttributeParser : ProductAttributeParser
{

    #region Fields

    #endregion

    #region Ctor

    public CustomProductAttributeParser(ICurrencyService currencyService,
        IDownloadService downloadService,
        ILocalizationService localizationService,
        IProductAttributeService productAttributeService,
        IRepository<ProductAttributeValue> productAttributeValueRepository,
        IWorkContext workContext) : base(currencyService,
            downloadService,
            localizationService,
            productAttributeService,
            productAttributeValueRepository,
            workContext)
    {
    }

    #endregion

    #region Utilities

    #endregion

    #region Product attributes

    /// <summary>
    /// Check whether condition of some attribute is met (if specified). Return "null" if not condition is specified
    /// </summary>
    /// <param name="pam">Product attribute</param>
    /// <param name="selectedAttributesXml">Selected attributes (XML format)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the result
    /// </returns>
    public override async Task<bool?> IsConditionMetAsync(ProductAttributeMapping pam, string selectedAttributesXml)
    {
        ArgumentNullException.ThrowIfNull(pam);

        var conditionAttributeXml = pam.ConditionAttributeXml;
        if (string.IsNullOrEmpty(conditionAttributeXml))
            //no condition
            return null;

        //load an attribute this one depends on
        var dependOnAttribute = (await ParseProductAttributeMappingsAsync(conditionAttributeXml)).FirstOrDefault();
        if (dependOnAttribute == null)
            return true;

        var valuesThatShouldBeSelected = ParseValues(conditionAttributeXml, dependOnAttribute.Id)
            //a workaround here:
            //ConditionAttributeXml can contain "empty" values (nothing is selected)
            //but in other cases (like below) we do not store empty values
            //that's why we remove empty values here
            // .Where(x => !string.IsNullOrEmpty(x)) - removed for Accommodation
            .ToList();
        var selectedValues = ParseValues(selectedAttributesXml, dependOnAttribute.Id);
        if (valuesThatShouldBeSelected.Count != selectedValues.Count)
            return false;

        //compare values
        var allFound = true;
        foreach (var t1 in valuesThatShouldBeSelected)
        {
            if (t1 != "")
            {
                var found = false;
                foreach (var t2 in selectedValues)
                    if (t1 == t2)
                        found = true;
                if (!found)
                    allFound = false;
            }
        }

        return allFound;
    }

    /// <summary>
    /// Parse product rental dates on the product details page
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>

    public override void ParseRentalDates(Product product, IFormCollection form, out DateTime? startDate, out DateTime? endDate)
    {
        startDate = null;
        endDate = null;

        if (product.IsRental)
        {
            var startControlId = $"rental_start_date_{product.Id}";
            var endControlId = $"rental_end_date_{product.Id}";
            var ctrlStartDate = form[startControlId];
            var ctrlEndDate = form[endControlId];

            if (!string.IsNullOrEmpty(ctrlStartDate) && !string.IsNullOrEmpty(ctrlEndDate))
            {
                try
                {
                    //currently we support only this format (as in the \Views\Product\_RentalInfo.cshtml file)
                    var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

                    string datePickerFormat = apolloCoreService.GetLocalisedDisplayShortDateFormatAsync().GetAwaiter().GetResult();
                    startDate = DateTime.TryParseExact(ctrlStartDate, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStartDate) ? parsedStartDate : (DateTime?)null;
                    endDate = DateTime.TryParseExact(ctrlEndDate, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEndDate) ? parsedEndDate : (DateTime?)null;
                }
                catch
                {
                    // ignored
                }
            }
        }
    }

    /// <summary>
    /// Gets product attributes in XML format
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="errors">Errors</param>
    /// <returns>Attributes in XML format</returns>
    protected async override Task<string> GetProductAttributesXmlAsync(Product product, IFormCollection form, List<string> errors)
    {
        var attributesXml = string.Empty;
        var productAttributes = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
        foreach (var attribute in productAttributes)
        {
            var controlId = $"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}";
            var ctrlAttributes = form[controlId];

            switch (attribute.AttributeControlType)
            {
                case AttributeControlType.DropdownList:
                case AttributeControlType.RadioList:
                case AttributeControlType.ColorSquares:
                case AttributeControlType.ImageSquares:

                    if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                    {
                        var selectedAttributeId = int.TryParse(ctrlAttributes, out var parsedAttributeId) ? parsedAttributeId : 0;
                        if (selectedAttributeId > 0)
                        {
                            //get quantity entered by customer
                            var quantity = 1;
                            var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{selectedAttributeId}_qty"];
                            if (!StringValues.IsNullOrEmpty(quantityStr) &&
                                (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                                errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                            attributesXml = AddProductAttribute(attributesXml,
                                attribute, selectedAttributeId.ToString(), quantity > 1 ? (int?)quantity : null);
                        }
                    }

                    break;

                case AttributeControlType.Checkboxes:

                    if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                    {
                        foreach (var item in ctrlAttributes.ToString()
                            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            var selectedAttributeId = int.Parse(item);
                            if (selectedAttributeId > 0)
                            {
                                //get quantity entered by customer
                                var quantity = 1;
                                var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{item}_qty"];
                                if (!StringValues.IsNullOrEmpty(quantityStr) &&
                                    (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                                    errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                                attributesXml = AddProductAttribute(attributesXml,
                                    attribute, selectedAttributeId.ToString(), quantity > 1 ? (int?)quantity : null);
                            }
                        }
                    }

                    break;

                case AttributeControlType.ReadonlyCheckboxes:

                    //load read-only (already server-side selected) values
                    var attributeValues = await _productAttributeService.GetProductAttributeValuesAsync(attribute.Id);
                    foreach (var selectedAttributeId in attributeValues
                        .Where(v => v.IsPreSelected)
                        .Select(v => v.Id)
                        .ToList())
                    {
                        //get quantity entered by customer
                        var quantity = 1;
                        var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{selectedAttributeId}_qty"];
                        if (!StringValues.IsNullOrEmpty(quantityStr) &&
                            (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                            errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                        attributesXml = AddProductAttribute(attributesXml,
                            attribute, selectedAttributeId.ToString(), quantity > 1 ? (int?)quantity : null);
                    }

                    break;

                case AttributeControlType.TextBox:
                case AttributeControlType.MultilineTextbox:
                    if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                    {
                        var enteredText = ctrlAttributes.ToString().Trim();
                        attributesXml = AddProductAttribute(attributesXml, attribute, enteredText);
                    }
                    break;

                case AttributeControlType.Datepicker:
                    var day = form[controlId + "_day"];
                    var month = form[controlId + "_month"];
                    var year = form[controlId + "_year"];
                    DateTime? selectedDate = null;
                    try
                    {
                        if (int.TryParse(year, out var parsedYear) &&
                            int.TryParse(month, out var parsedMonth) &&
                            int.TryParse(day, out var parsedDay))
                        {
                            selectedDate = new DateTime(parsedYear, parsedMonth, parsedDay);
                        }
                    }
                    catch
                    {
                    }

                    if (selectedDate.HasValue)
                        attributesXml = AddProductAttribute(attributesXml, attribute, selectedDate.Value.ToString("D"));
                    break;

                case AttributeControlType.FileUpload:
                    {
                        Guid.TryParse(form[controlId], out var downloadGuid);
                        var download = await _downloadService.GetDownloadByGuidAsync(downloadGuid);
                        if (download != null)
                        {
                            attributesXml = AddProductAttribute(attributesXml,
                                attribute, download.DownloadGuid.ToString());
                        }
                    }
                    break;

                default:
                    break;
            }
        }
        //validate conditional attributes (if specified)
        foreach (var attribute in productAttributes)
        {
            var conditionMet = await IsConditionMetAsync(attribute, attributesXml);
            if (conditionMet.HasValue && !conditionMet.Value)
            {
                attributesXml = RemoveProductAttribute(attributesXml, attribute);
            }
        }
        return attributesXml;
    }

    #endregion

}