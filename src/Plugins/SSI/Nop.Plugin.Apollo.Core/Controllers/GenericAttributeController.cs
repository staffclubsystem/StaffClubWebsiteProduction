using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Common;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Areas.Admin.Models;
using Nop.Services.Common;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.Core.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
public class GenericAttributeController : BasePluginController
{
    private readonly IRepository<GenericAttribute> _genericAttributeRepository;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IPermissionService _permissionService;

    public GenericAttributeController(
        IRepository<GenericAttribute> genericAttributeRepository,
        IGenericAttributeService genericAttributeService,
        IPermissionService permissionService)
    {
        _genericAttributeRepository = genericAttributeRepository;
        _genericAttributeService = genericAttributeService;
        _permissionService = permissionService;
    }

    public async Task<IActionResult> List()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var model = new GenericAttributeSearchModel();
        model.SetGridPageSize();
        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/GenericAttribute/List.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> List(GenericAttributeSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var query = _genericAttributeRepository.Table;

        if (!string.IsNullOrWhiteSpace(searchModel.SearchKeyGroup))
            query = query.Where(x => x.KeyGroup.Contains(searchModel.SearchKeyGroup));

        if (!string.IsNullOrWhiteSpace(searchModel.SearchKey))
            query = query.Where(x => x.Key.Contains(searchModel.SearchKey));

        if (searchModel.SearchEntityId.HasValue)
            query = query.Where(x => x.EntityId == searchModel.SearchEntityId.Value);

        if (searchModel.SearchStoreId.HasValue)
            query = query.Where(x => x.StoreId == searchModel.SearchStoreId.Value);

        query = query.OrderBy(x => x.KeyGroup).ThenBy(x => x.EntityId).ThenBy(x => x.Key);

        var attributes = await query.ToPagedListAsync(searchModel.Page - 1, searchModel.PageSize);

        var model = new GenericAttributeListModel().PrepareToGrid(searchModel, attributes, () =>
            attributes.Select(x => new GenericAttributeModel
            {
                Id = x.Id,
                EntityId = x.EntityId,
                KeyGroup = x.KeyGroup,
                Key = x.Key,
                Value = x.Value,
                StoreId = x.StoreId,
                CreatedOrUpdatedDateUTC = x.CreatedOrUpdatedDateUTC
            }));

        return Json(model);
    }

    public async Task<IActionResult> Create()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/GenericAttribute/Create.cshtml", new GenericAttributeModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(GenericAttributeModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        if (!ModelState.IsValid)
            return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/GenericAttribute/Create.cshtml", model);

        var attribute = new GenericAttribute
        {
            EntityId = model.EntityId,
            KeyGroup = model.KeyGroup?.Trim(),
            Key = model.Key?.Trim(),
            Value = model.Value,
            StoreId = model.StoreId
        };

        await _genericAttributeService.InsertAttributeAsync(attribute);
        return RedirectToAction(nameof(Edit), new { id = attribute.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var attribute = await _genericAttributeRepository.GetByIdAsync(id);
        if (attribute == null)
            return RedirectToAction(nameof(List));

        var model = new GenericAttributeModel
        {
            Id = attribute.Id,
            EntityId = attribute.EntityId,
            KeyGroup = attribute.KeyGroup,
            Key = attribute.Key,
            Value = attribute.Value,
            StoreId = attribute.StoreId,
            CreatedOrUpdatedDateUTC = attribute.CreatedOrUpdatedDateUTC
        };

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/GenericAttribute/Edit.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(GenericAttributeModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var attribute = await _genericAttributeRepository.GetByIdAsync(model.Id);
        if (attribute == null)
            return RedirectToAction(nameof(List));

        if (!ModelState.IsValid)
            return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/GenericAttribute/Edit.cshtml", model);

        attribute.EntityId = model.EntityId;
        attribute.KeyGroup = model.KeyGroup?.Trim();
        attribute.Key = model.Key?.Trim();
        attribute.Value = model.Value;
        attribute.StoreId = model.StoreId;

        await _genericAttributeService.UpdateAttributeAsync(attribute);
        return RedirectToAction(nameof(Edit), new { id = attribute.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var attribute = await _genericAttributeRepository.GetByIdAsync(id);
        if (attribute != null)
            await _genericAttributeService.DeleteAttributeAsync(attribute);

        return RedirectToAction(nameof(List));
    }
}
