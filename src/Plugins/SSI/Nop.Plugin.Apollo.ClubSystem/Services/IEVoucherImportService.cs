namespace Nop.Plugin.Apollo.ClubSystem.Services;

public interface IEVoucherImportService
{
    Task ImportTicketsFromXlsxAsync(Stream stream);
}
