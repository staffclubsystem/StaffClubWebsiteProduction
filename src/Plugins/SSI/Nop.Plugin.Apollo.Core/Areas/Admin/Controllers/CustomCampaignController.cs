using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Messages;
using Nop.Services.Catalog;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Controllers;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Areas.Admin.Models.Messages;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Plugin.Apollo.Core.Areas.Admin.Models;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Controllers;

public class CustomCampaignController : CampaignController
{

    #region Fields

    private readonly IMessageTemplateService _messageTemplateService;
    private readonly IProductService _productService;
    private readonly ApolloCoreSettings _apolloCoreSettings;
    private readonly IMessageTokenProvider _messageTokenProvider;
    private readonly ITokenizer _tokenizer;
    private readonly IApolloCampaignService _apolloCampaignService;

    #endregion

    #region Ctor

    public CustomCampaignController(
        EmailAccountSettings emailAccountSettings,
        ICampaignModelFactory campaignModelFactory,
        ICampaignService campaignService,
        ICustomerActivityService customerActivityService,
        IDateTimeHelper dateTimeHelper,
        IEmailAccountService emailAccountService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        IPermissionService permissionService,
        IStoreContext storeContext,
        IStoreService storeService,
        IWorkContext workContext,
        IMessageTemplateService messageTemplateService,
        IProductService productService,
        ApolloCoreSettings apolloCoreSettings,
        IMessageTokenProvider messageTokenProvider,
        ITokenizer tokenizer,
        IApolloCampaignService apolloCampaignService) : base(
            emailAccountSettings,
            campaignModelFactory,
            campaignService,
            customerActivityService,
            dateTimeHelper,
            emailAccountService,
            localizationService,
            notificationService,
            newsLetterSubscriptionService,
            permissionService,
            storeContext,
            storeService,
            workContext)
    {
        _messageTemplateService = messageTemplateService;
        _productService = productService;
        _apolloCoreSettings = apolloCoreSettings;
        _messageTokenProvider = messageTokenProvider;
        _tokenizer = tokenizer;
        _apolloCampaignService = apolloCampaignService;
    }

    #endregion

    #region Modules

    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_VIEW)]
    public override async Task<IActionResult> List()
    {
        //prepare model
        var model = await _campaignModelFactory.PrepareCampaignSearchModelAsync(new CampaignSearchModel());

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/List.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_VIEW)]
    public override async Task<IActionResult> List(CampaignSearchModel searchModel)
    {
        //prepare model
        var model = await _campaignModelFactory.PrepareCampaignListModelAsync(searchModel);

        return Json(model);
    }

    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public override async Task<IActionResult> Create()
    {
        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(new CampaignModel(), null);
        var model = await PrepareApolloCampaignModelAsync(baseModel);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Create.cshtml", model);
    }

    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public override async Task<IActionResult> Create(CampaignModel model, bool continueEditing)
    {
        if (ModelState.IsValid)
        {
            var campaign = model.ToEntity<Campaign>();

            campaign.CreatedOnUtc = DateTime.UtcNow;
            campaign.DontSendBeforeDateUtc = model.DontSendBeforeDate.HasValue ?
                (DateTime?)_dateTimeHelper.ConvertToUtcTime(model.DontSendBeforeDate.Value) : null;

            await _campaignService.InsertCampaignAsync(campaign);

            //activity log
            await _customerActivityService.InsertActivityAsync("AddNewCampaign",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.AddNewCampaign"), campaign.Id), campaign);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Promotions.Campaigns.Added"));

            return continueEditing ? RedirectToAction("Edit", new { id = campaign.Id }) : RedirectToAction("List");
        }

        //prepare model
        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(model, null);
        var prepared = await PrepareApolloCampaignModelAsync(baseModel);

        //if we got this far, something failed, redisplay form
        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Create.cshtml", prepared);
    }

    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_VIEW)]
    public override async Task<IActionResult> Edit(int id)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(id);
        if (campaign == null)
            return RedirectToAction("List");

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(null, campaign);
        var model = await PrepareApolloCampaignModelAsync(baseModel);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Edit.cshtml", model);
    }

    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_VIEW)]
    public async Task<IActionResult> Display(int id)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(id);
        if (campaign == null)
            return RedirectToAction("List");

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(null, campaign);
        var model = await PrepareApolloCampaignDisplayModelAsync(baseModel, id);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Display.cshtml", model);
    }

    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_VIEW)]
    public async Task<IActionResult> DisplayContent(int id)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(id);
        if (campaign == null)
            return NotFound();

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(null, campaign);
        var model = await PrepareApolloCampaignDisplayModelAsync(baseModel, id);

        var css = _apolloCoreSettings.CampaignCss ?? string.Empty;
        var html = $@"<!DOCTYPE html>
            <html>
            <head>
            <meta charset=""utf-8"">
            <meta name=""viewport"" content=""width=device-width, initial-scale=1"">
            <style>
            html, body {{ margin: 0; padding: 0; }}
            body {{ padding: 24px; }}
            {css}
            </style>
            </head>
            <body>
            {model.Body}
            </body>
            </html>";

        return Content(html, "text/html", Encoding.UTF8);
    }

    [HttpPost]
    [ParameterBasedOnFormName("save-continue", "continueEditing")]
    [FormValueRequired("save", "save-continue")]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public override async Task<IActionResult> Edit(CampaignModel model, bool continueEditing)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(model.Id);
        if (campaign == null)
            return RedirectToAction("List");

        if (ModelState.IsValid)
        {
            campaign = model.ToEntity(campaign);
            campaign.DontSendBeforeDateUtc = model.DontSendBeforeDate.HasValue
                ? _dateTimeHelper.ConvertToUtcTime(model.DontSendBeforeDate.Value)
                : null;

            await _campaignService.UpdateCampaignAsync(campaign);

            await _customerActivityService.InsertActivityAsync("EditCampaign",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditCampaign"), campaign.Id), campaign);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Promotions.Campaigns.Updated"));

            return continueEditing ? RedirectToAction("Edit", new { id = campaign.Id }) : RedirectToAction("List");
        }

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(model, campaign, true);
        var prepared = await PrepareApolloCampaignModelAsync(baseModel, true);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Edit.cshtml", prepared);
    }

    [HttpPost]
    [FormValueRequired("send-test-email")]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_SEND_EMAILS)]
    public async Task<IActionResult> SendTestEmail(ApolloCampaignModel model)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(model.Id);
        if (campaign == null)
            return RedirectToAction("List");

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(null, campaign);
        var prepared = await PrepareApolloCampaignDisplayModelAsync(baseModel, model.Id);

        if (!CommonHelper.IsValidEmail(model.TestEmail))
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.WrongEmail"));
            return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Display.cshtml", prepared);
        }

        try
        {
            var emailAccount = await GetEmailAccountAsync(model.EmailAccountId);
            var store = await _storeContext.GetCurrentStoreAsync();
            var subscription = (await _newsLetterSubscriptionService
                .GetNewsLetterSubscriptionsByEmailAsync(model.TestEmail, storeId: store.Id, subscriptionTypeId: model.NewsLetterSubscriptionTypeId))
                .FirstOrDefault();

            if (subscription != null)
                await _apolloCampaignService.SendCampaignAsync(campaign, emailAccount, new List<NewsLetterSubscription> { subscription });
            else
            {
                var workingLanguage = await _workContext.GetWorkingLanguageAsync();
                await _apolloCampaignService.SendCampaignAsync(campaign, emailAccount, model.TestEmail, workingLanguage.Id);
            }

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Promotions.Campaigns.TestEmailSentToCustomers"));
            return RedirectToAction("Edit", new { id = campaign.Id });
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
        }

        var errorModel = await PrepareApolloCampaignModelAsync(model, true);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Display.cshtml", errorModel);
    }

    [HttpPost]
    [FormValueRequired("send-mass-email")]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_SEND_EMAILS)]
    public async Task<IActionResult> SendMassEmail(ApolloCampaignModel model)
    {
        var campaign = await _campaignService.GetCampaignByIdAsync(model.Id);
        if (campaign == null)
            return RedirectToAction("List");

        var baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(null, campaign);
        var preparded = await PrepareApolloCampaignDisplayModelAsync(baseModel, model.Id);

        try
        {
            var emailAccount = await GetEmailAccountAsync(model.EmailAccountId);
            var storeId = (await _storeService.GetStoreByIdAsync(campaign.StoreId))?.Id ?? 0;
            var subscriptions = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync(
                storeId: storeId,
                customerRoleId: model.CustomerRoleId,
                subscriptionTypeId: model.NewsLetterSubscriptionTypeId,
                isActive: true)).DistinctBy(x => x.Email);

            var totalEmailsSent = await _apolloCampaignService.SendCampaignAsync(campaign, emailAccount, subscriptions);

            _notificationService.SuccessNotification(string.Format(
                await _localizationService.GetResourceAsync("Admin.Promotions.Campaigns.MassEmailSentToCustomers"),
                totalEmailsSent));

            return RedirectToAction("Edit", new { id = campaign.Id });
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
        }

        var errorModel = await PrepareApolloCampaignModelAsync(model, true);
        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Display.cshtml", errorModel);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public async Task<IActionResult> LoadTemplate(ApolloCampaignModel model)
    {
        var prepared = await PrepareApolloCampaignModelAsync(model);

        if (model.MessageTemplateId > 0)
        {
            var template = await _messageTemplateService.GetMessageTemplateByIdAsync(model.MessageTemplateId);
            if (template != null)
            {
                prepared.Subject = template.Subject;
                prepared.Body = template.Body;
            }
        }

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Create.cshtml", prepared);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public async Task<IActionResult> Build(ApolloCampaignModel model)
    {
        var prepared = await PrepareApolloCampaignModelAsync(model);

        if (model.SelectedProductIds?.Any() == true)
            prepared.Body = await BuildCampaignBodyAsync(prepared.Body, model.SelectedProductIds);

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Create.cshtml", prepared);
    }

    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    [CheckPermission(StandardPermission.Promotions.CAMPAIGNS_CREATE_EDIT)]
    public async Task<IActionResult> Create(ApolloCampaignModel model, bool continueEditing)
    {
        if (ModelState.IsValid)
        {
            var campaign = model.ToEntity<Campaign>();
            campaign.CreatedOnUtc = DateTime.UtcNow;
            campaign.DontSendBeforeDateUtc = model.DontSendBeforeDate.HasValue
                ? _dateTimeHelper.ConvertToUtcTime(model.DontSendBeforeDate.Value)
                : null;

            await _campaignService.InsertCampaignAsync(campaign);

            await _customerActivityService.InsertActivityAsync("AddNewCampaign",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.AddNewCampaign"), campaign.Id), campaign);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Promotions.Campaigns.Added"));

            return continueEditing ? RedirectToAction("Edit", new { id = campaign.Id }) : RedirectToAction("List");
        }

        var prepared = await PrepareApolloCampaignModelAsync(model, true);
        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/Campaign/Create.cshtml", prepared);
    }

    private async Task<ApolloCampaignModel> PrepareApolloCampaignModelAsync(CampaignModel source, bool excludeProperties = false)
    {
        CampaignModel baseModel;

        if (source is ApolloCampaignModel apolloSource)
        {
            baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(apolloSource, null, excludeProperties);
        }
        else
        {
            baseModel = source;
        }

        var model = new ApolloCampaignModel
        {
            Id = baseModel.Id,
            Name = baseModel.Name,
            Subject = baseModel.Subject,
            Body = baseModel.Body,
            StoreId = baseModel.StoreId,
            CustomerRoleId = baseModel.CustomerRoleId,
            NewsLetterSubscriptionTypeId = baseModel.NewsLetterSubscriptionTypeId,
            CreatedOn = baseModel.CreatedOn,
            DontSendBeforeDate = baseModel.DontSendBeforeDate,
            AllowedTokens = baseModel.AllowedTokens,
            EmailAccountId = baseModel.EmailAccountId,
            TestEmail = baseModel.TestEmail,
            CopyCampaignModel = baseModel.CopyCampaignModel,
            AvailableStores = baseModel.AvailableStores,
            AvailableCustomerRoles = baseModel.AvailableCustomerRoles,
            AvailableNewsLetterSubscriptionTypes = baseModel.AvailableNewsLetterSubscriptionTypes,
            AvailableEmailAccounts = baseModel.AvailableEmailAccounts,
            CampaignCss = _apolloCoreSettings.CampaignCss ?? string.Empty
        };

        if (source is ApolloCampaignModel posted)
        {
            model.MessageTemplateId = posted.MessageTemplateId;
            model.SelectedProductIds = posted.SelectedProductIds ?? new List<int>();
        }

        var templates = await _messageTemplateService.GetAllMessageTemplatesAsync(model.StoreId, isActive: true);
        foreach (var template in templates.OrderBy(x => x.Name))
        {
            if (template.Name.Contains("NewsLetter.Layout."))
                model.AvailableMessageTemplates.Add(new SelectListItem(template.Name.Replace("NewsLetter.Layout.",""), template.Id.ToString()));
        }

        model.AvailableMessageTemplates.Insert(0, new SelectListItem("Select message template", "0"));

        var products = await _productService.SearchProductsAsync(
            storeId: model.StoreId,
            showHidden: true,
            pageSize: int.MaxValue);

        foreach (var product in products.OrderBy(x => x.Name))
            model.AvailableProducts.Add(new SelectListItem(product.Name, product.Id.ToString(),
                model.SelectedProductIds.Contains(product.Id)));

        return model;
    }

    private async Task<ApolloCampaignModel> PrepareApolloCampaignDisplayModelAsync(CampaignModel source, int subscriptionId)
    {
        CampaignModel baseModel;

        if (source is ApolloCampaignModel apolloSource)
        {
            baseModel = await _campaignModelFactory.PrepareCampaignModelAsync(apolloSource, null);
        }
        else
        {
            baseModel = source;
        }

        var model = new ApolloCampaignModel
        {
            Id = baseModel.Id,
            Name = baseModel.Name,
            Subject = baseModel.Subject,
            Body = baseModel.Body ?? string.Empty,
            StoreId = baseModel.StoreId,
            CustomerRoleId = baseModel.CustomerRoleId,
            NewsLetterSubscriptionTypeId = baseModel.NewsLetterSubscriptionTypeId,
            CreatedOn = baseModel.CreatedOn,
            DontSendBeforeDate = baseModel.DontSendBeforeDate,
            AllowedTokens = baseModel.AllowedTokens,
            EmailAccountId = baseModel.EmailAccountId,
            TestEmail = baseModel.TestEmail,
            CopyCampaignModel = baseModel.CopyCampaignModel,
            AvailableStores = baseModel.AvailableStores,
            AvailableCustomerRoles = baseModel.AvailableCustomerRoles,
            AvailableNewsLetterSubscriptionTypes = baseModel.AvailableNewsLetterSubscriptionTypes,
            AvailableEmailAccounts = baseModel.AvailableEmailAccounts,
            CampaignCss = _apolloCoreSettings.CampaignCss ?? string.Empty
        };

        if (source is ApolloCampaignModel posted)
        {
            model.MessageTemplateId = posted.MessageTemplateId;
            model.SelectedProductIds = posted.SelectedProductIds ?? new List<int>();
        }

        var emailAccount = await _emailAccountService.GetEmailAccountByIdAsync(baseModel.EmailAccountId);
        var language = await _workContext.GetWorkingLanguageAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();

        var tokens = new List<Token>();

        if (customer != null)
        {
            await _messageTokenProvider.AddCustomerTokensAsync(tokens, customer);

            var subscriptions = await _newsLetterSubscriptionService.GetNewsLetterSubscriptionsByEmailAsync(customer.Email);

            await _messageTokenProvider.AddStoreTokensAsync(tokens, await _storeContext.GetCurrentStoreAsync(), emailAccount, language.Id);
            await _messageTokenProvider.AddNewsLetterSubscriptionTokensAsync(tokens, subscriptions.FirstOrDefault());

            model.Subject = _tokenizer.Replace(model.Subject, tokens, false);
            model.Body = _tokenizer.Replace(model.Body, tokens, true);
        }

        return model;
    }

    private async Task<string> BuildCampaignBodyAsync(string currentBody, IEnumerable<int> productIds)
    {
        var products = await _productService.GetProductsByIdsAsync(productIds.Distinct().ToArray());
        if (!products.Any())
            return currentBody;

        const string markerPrefix = "<!-- APOLLO_CAMPAIGN_";
        const string markerSuffix = " -->";

        var markerStart = currentBody?.IndexOf(markerPrefix, StringComparison.OrdinalIgnoreCase) ?? -1;
        if (markerStart < 0)
        {
            _notificationService.ErrorNotification("No Apollo campaign product template marker was found.");
            return currentBody;
        }

        var templateNameStart = markerStart + markerPrefix.Length;
        var markerEnd = currentBody.IndexOf(markerSuffix, templateNameStart, StringComparison.OrdinalIgnoreCase);
        if (markerEnd < 0)
        {
            _notificationService.ErrorNotification("The Apollo campaign product template marker is invalid.");
            return currentBody;
        }

        var productTemplateName = currentBody[templateNameStart..markerEnd].Trim();
        if (string.IsNullOrWhiteSpace(productTemplateName))
        {
            _notificationService.ErrorNotification("The Apollo campaign product template name is empty.");
            return currentBody;
        }

        var productMarker = currentBody[markerStart..(markerEnd + markerSuffix.Length)];

        var store = await _storeContext.GetCurrentStoreAsync();
        var language = await _workContext.GetWorkingLanguageAsync();
        var productTemplates = await _messageTemplateService.GetMessageTemplatesByNameAsync(productTemplateName, store.Id);
        var productTemplate = productTemplates.FirstOrDefault(x => x.IsActive);

        if (productTemplate == null)
        {
            _notificationService.ErrorNotification($"Message template '{productTemplateName}' was not found or is not active.");
            return currentBody;
        }

        var cards = new StringBuilder();
        cards.Append("<table role=\"presentation\" class=\"apollo-campaign-products\" width=\"100%\" cellspacing=\"0\" cellpadding=\"0\" border=\"0\">");

        foreach (var product in products)
        {
            var tokens = new List<Token>();
            await _messageTokenProvider.AddProductTokensAsync(tokens, product, language.Id);

            var productBody = _tokenizer.Replace(productTemplate.Body, tokens, true);

            cards.Append("<tr><td class=\"campaign-product-spacer\" height=\"20\">&nbsp;</td></tr>");
            cards.Append("<tr><td>");
            cards.Append(productBody);
            cards.Append("</td></tr>");
        }

        cards.Append("</table>");

        const string beginMarker = "<!-- APOLLO_CAMPAIGN_PRODUCTS_BEGIN -->";
        const string endMarker = "<!-- APOLLO_CAMPAIGN_PRODUCTS_END -->";
        var insertion = $"{beginMarker}{cards}{endMarker}";

        var beginIndex = currentBody.IndexOf(beginMarker, StringComparison.OrdinalIgnoreCase);
        var endIndex = currentBody.IndexOf(endMarker, StringComparison.OrdinalIgnoreCase);
        if (beginIndex >= 0 && endIndex > beginIndex)
            return currentBody[..beginIndex] + insertion + currentBody[(endIndex + endMarker.Length)..];

        return currentBody.Replace(productMarker, insertion, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
