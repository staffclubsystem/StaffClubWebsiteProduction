using Nop.Data.Mapping;
using Nop.Plugin.Apollo.POS.Domain;

namespace Nop.Plugin.Apollo.POS.Data;

/// <summary>
/// Keeps repository table resolution aligned with the stable migration table names.
/// </summary>
public sealed class DepositEntityNameCompatibility : INameCompatibility
{
    public Dictionary<Type, string> TableNames => new()
    {
        [typeof(DepositOrder)] = "ApolloPOS_DepositOrder",
        [typeof(DepositTransaction)] = "ApolloPOS_DepositTransaction"
    };

    public Dictionary<(Type, string), string> ColumnName => new();
}
