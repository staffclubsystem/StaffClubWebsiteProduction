namespace Nop.Plugin.Apollo.ClubSystem.Services;

public interface IClubMembershipHrImportService
{
  Task ImportFromXlsxAsync(Stream stream, bool importCustomerDetails);
}
