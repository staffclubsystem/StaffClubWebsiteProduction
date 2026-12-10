namespace Nop.Plugin.Apollo.Core.Models;

public class ApolloPluginInfoModel
{
    public ApolloPluginInfoModel()
    {
        CreatedOn = DateTime.UtcNow;
        AssemblyName = string.Empty;
        FileName = string.Empty;
        FilePath = string.Empty;
        BuildType = string.Empty;
        AssemblyVersion = string.Empty; 
        FileVersion = string.Empty;
        Description = string.Empty;
    }

    public string AssemblyName { get; set; }

    public string FileName { get; set; }

    public string FilePath { get; set; }

    public string BuildType { get; set; }

    public string AssemblyVersion { get; set; }

    public string FileVersion { get; set; }

    public string Description { get; set; }

    public DateTime CreatedOn { get; set; }
}
