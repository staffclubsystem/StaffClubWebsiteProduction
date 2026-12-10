using Nop.Data.Mapping;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Infrastructure;

namespace Nop.Plugin.Apollo.Core.Data.Mapping;

public class ApolloCoreNameCompatibility : INameCompatibility
{
    public Dictionary<Type, string> TableNames => new()
    {
        { typeof(Ticket), EVoucherDefaults.TableName }
    };

    public Dictionary<(Type, string), string> ColumnName => new();
}
