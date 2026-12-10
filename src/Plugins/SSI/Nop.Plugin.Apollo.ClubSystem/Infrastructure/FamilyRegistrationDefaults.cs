namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

/// <summary>
/// Defaults for Family Event registration attribute and formats.
/// </summary>
public static class FamilyRegistrationDefaults
{
    public const string FamilyBookingAttributeName = "Family Booking";

    public const string FamilyEventTemplateName = "Family Event";

    public const string FamilyEventViewPath = "ProductTemplate.FamilyEvent";

    /// <summary>
    /// Widget zone on Family Event product page, after full description (inside the product form).
    /// </summary>
    public const string FamilyEventAttendeeWidgetZone = "family_event_attendee_selector";

    public const string AdultFormatResourceKey = "FamilyMember.AdultFormat";

    public const string ChildFormatResourceKey = "FamilyMember.ChildFormat";

    public const string AdultPrefix = "Adult:";

    public const string ChildPrefix = "Child:";
}
