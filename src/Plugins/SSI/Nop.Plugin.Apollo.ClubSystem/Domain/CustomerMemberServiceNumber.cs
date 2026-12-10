using Nop.Core;

namespace Nop.Plugin.Apollo.ClubSystem.Domain;

/// <summary>
/// Maps to Customer table for MSN column access.
/// </summary>
public class CustomerMemberServiceNumber : BaseEntity
{
    public string MemberServiceNumber { get; set; }
}
