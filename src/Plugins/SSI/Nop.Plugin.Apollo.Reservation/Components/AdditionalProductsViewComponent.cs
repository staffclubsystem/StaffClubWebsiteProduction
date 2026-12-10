using Microsoft.AspNetCore.Mvc;

using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Reservation.Factories;

namespace Nop.Plugin.Apollo.Reservation.Components
{
    [ViewComponent(Name = "AdditionalProducts")]
    public class AdditionalProductsViewComponent : NopViewComponent
    {
        protected readonly IAccommodationSearchModelFactory _accommodationSearchModelFactory;
        protected readonly ICustomProductModelFactory _customProductModelFactory;
        protected readonly IProductService _productService;

        public AdditionalProductsViewComponent(IAccommodationSearchModelFactory accommodationSearchModelFactory,
            ICustomProductModelFactory customProductModelFactory,
            IProductService productService)
        {
            _accommodationSearchModelFactory = accommodationSearchModelFactory;
            _customProductModelFactory = customProductModelFactory;
            _productService = productService;
        }

        public async Task<IViewComponentResult> InvokeAsync(int parentId, int productId, DateTime? startDate, DateTime? endDate, int roomTypeId)
        {
            List<Product> additionalProductList = new List<Product>();
            var model = new Nop.Web.Models.Catalog.ProductDetailsModel();

            var product = await _productService.GetProductByIdAsync(parentId);
            if (product != null)
            {
                var relatedProducts = await _productService.GetRelatedProductsByProductId1Async(parentId);
                if (relatedProducts != null)
                {
                    foreach (var rp in relatedProducts)
                    {
                        var relatedProduct = await _productService.GetProductByIdAsync(rp.ProductId2);
                        {
                            var associatedProducts = await _productService.GetAssociatedProductsAsync(relatedProduct.Id);
                            if (relatedProducts != null && additionalProductList != null)
                            {
                                foreach (var ap in associatedProducts)
                                    additionalProductList.Add(ap);

                                if (additionalProductList != null && additionalProductList.Count > 0)
                                {
                                    model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(relatedProduct, additionalProductList, false, true);
                                    model.ManageInventoryMethod = (ManageInventoryMethod)productId;
                                }
                            }
                        }
                    }
                }
            }

            return View("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/Shared/Components/AdditionalProducts/Default.cshtml", model);
        }
    }
}
