namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Parses Family Booking attribute text into attendee rows for export.
/// </summary>
public interface IFamilyAttendeeParser
{
    /// <summary>
    /// Parses attribute description / raw multiline text into family attendees.
    /// </summary>
    /// <param name="attributeText">Order item AttributeDescription or raw Adult:/Child: lines</param>
    /// <returns>Attendee rows (one per Adult:/Child: line)</returns>
    IList<FamilyAttendee> Parse(string attributeText);
}

/// <summary>
/// One Adult: or Child: attendee line for Family Tickets export.
/// </summary>
public class FamilyAttendee
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Blank for adults; Boy/Girl for children.
    /// </summary>
    public string Sex { get; set; } = string.Empty;

    /// <summary>
    /// 999 for adults; stamped age for children.
    /// </summary>
    public int Age { get; set; }

    public bool IsAdult { get; set; }
}
