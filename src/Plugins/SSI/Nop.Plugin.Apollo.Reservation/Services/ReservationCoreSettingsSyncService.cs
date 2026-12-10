using Nop.Services.Configuration;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

public interface IReservationCoreSettingsSyncService
{
    Task SyncToCoreSettingsAsync(ApolloReservationSettings reservationSettings, int storeScope);
}

public class ReservationCoreSettingsSyncService : IReservationCoreSettingsSyncService
{
    private readonly ISettingService _settingService;

    public ReservationCoreSettingsSyncService(ISettingService settingService)
    {
        _settingService = settingService;
    }

    public async Task SyncToCoreSettingsAsync(ApolloReservationSettings reservationSettings, int storeScope)
    {
        var coreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        MapSharedSettings(reservationSettings, coreSettings);
        MapReservationSpecificSharedSettings(reservationSettings, coreSettings);

        await _settingService.SaveSettingAsync(coreSettings, storeScope);
    }

    private static void MapSharedSettings(ApolloSharedSettings source, ApolloSharedSettings target)
    {
        target.SupportedStoreThemes = source.SupportedStoreThemes;
        target.AttachFileLocation = source.AttachFileLocation;

        target.UseCustomTemplatesAjaxCart = source.UseCustomTemplatesAjaxCart;
        target.DisplayQuantityEntry = source.DisplayQuantityEntry;
        target.DisplayCustomerCalendar = source.DisplayCustomerCalendar;
        target.SeparateProductBookings = source.SeparateProductBookings;
        target.OnlyBookOneProductType = source.OnlyBookOneProductType;
        target.DisplayCartAfterAddingProduct = source.DisplayCartAfterAddingProduct;
        target.GroupPriceDoNotDisplayZero = source.GroupPriceDoNotDisplayZero;

        target.AutomaticallyCancelOrders = source.AutomaticallyCancelOrders;
        target.SendOrderReminders = source.SendOrderReminders;
        target.OrderReminderDays = source.OrderReminderDays;
        target.ReminderCheckTime = source.ReminderCheckTime;
        target.BeforeEndBookings = source.BeforeEndBookings;

        target.ReportType = source.ReportType;
        target.LogoSize = source.LogoSize;
        target.FontFileName = source.FontFileName;
        target.SalesSearchFromDays = source.SalesSearchFromDays;
        target.DisplayGroupProductName = source.DisplayGroupProductName;
        target.ReportFirstNameProductAttributeId = source.ReportFirstNameProductAttributeId;
        target.ReportLastNameProductAttributeId = source.ReportLastNameProductAttributeId;

        target.UseDateSelector = source.UseDateSelector;
        target.DefaultStartLeadtime = source.DefaultStartLeadtime;
        target.DefaultEndLeadtime = source.DefaultEndLeadtime;
        target.DefaultLookaheadDays = source.DefaultLookaheadDays;

        target.ProductAttributeIds = source.ProductAttributeIds;
    }

    private static void MapReservationSpecificSharedSettings(ApolloReservationSettings source, ApolloCoreSettings target)
    {
        target.ProductsAllowMultipleAttributes = source.BookingsAllowMultipleAttributes;
    }
}