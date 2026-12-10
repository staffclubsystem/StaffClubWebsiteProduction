namespace Nop.Plugin.Apollo.Core.Infrastructure;

public static class EVoucherDefaults
{
    public const string ManageEVouchersPermission = "Apollo.ClubSystem.ManageEVouchers";

    public const string TableName = "ApolloTicket";

    public const string CompletedCustomerNotificationTemplateName = "OrderCompleted.CustomerNotification.eVoucher";

    public const string CompletedEmailOrderNoteFragment = "\"Order completed\" eVoucher email";

    public const string MenuSystemName = "ClubSystem.EVouchers";

    public const string VoucherPdfRelativeFolder = "files/ExportImport";
}
