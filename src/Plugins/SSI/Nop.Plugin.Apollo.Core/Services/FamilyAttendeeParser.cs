using System.Net;
using System.Text.RegularExpressions;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Parses Adult: / Child: family registration lines from order attribute text.
/// </summary>
public class FamilyAttendeeParser : IFamilyAttendeeParser
{
    private static readonly Regex HtmlBreakRegex = new(@"<br\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex HtmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    /// <inheritdoc />
    public IList<FamilyAttendee> Parse(string attributeText)
    {
        var result = new List<FamilyAttendee>();
        if (string.IsNullOrWhiteSpace(attributeText))
            return result;

        var normalized = WebUtility.HtmlDecode(attributeText);
        normalized = HtmlBreakRegex.Replace(normalized, "\n");
        normalized = HtmlTagRegex.Replace(normalized, string.Empty);

        foreach (var rawLine in normalized.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            // Skip attribute label prefix e.g. "Family Booking:"
            if (line.StartsWith("Family Booking", StringComparison.OrdinalIgnoreCase) &&
                !line.Contains("Adult:", StringComparison.OrdinalIgnoreCase) &&
                !line.Contains("Child:", StringComparison.OrdinalIgnoreCase))
                continue;

            var adultIndex = line.IndexOf("Adult:", StringComparison.OrdinalIgnoreCase);
            var childIndex = line.IndexOf("Child:", StringComparison.OrdinalIgnoreCase);

            if (adultIndex >= 0 && (childIndex < 0 || adultIndex < childIndex))
            {
                var namePart = line[(adultIndex + "Adult:".Length)..].Trim();
                result.Add(CreateAdult(namePart));
                continue;
            }

            if (childIndex >= 0)
            {
                var childPart = line[(childIndex + "Child:".Length)..].Trim();
                result.Add(CreateChild(childPart));
            }
        }

        return result;
    }

    private static FamilyAttendee CreateAdult(string namePart)
    {
        SplitName(namePart, out var firstName, out var lastName);
        return new FamilyAttendee
        {
            FullName = namePart.Trim(),
            FirstName = firstName,
            LastName = lastName,
            Sex = string.Empty,
            Age = 999,
            IsAdult = true
        };
    }

    private static FamilyAttendee CreateChild(string childPart)
    {
        // Child: {Name} ({M|F}) Age: {n}
        var sex = string.Empty;
        var age = 0;
        var name = childPart;

        var parenIndex = childPart.IndexOf('(');
        if (parenIndex >= 0)
        {
            name = childPart[..parenIndex].Trim();
            var closeParen = childPart.IndexOf(')', parenIndex);
            if (closeParen > parenIndex)
            {
                var genderCode = childPart[(parenIndex + 1)..closeParen].Trim();
                sex = string.Equals(genderCode, "M", StringComparison.OrdinalIgnoreCase) ? "Boy" : "Girl";
            }

            var ageIndex = childPart.IndexOf("Age:", StringComparison.OrdinalIgnoreCase);
            if (ageIndex >= 0)
            {
                var ageText = childPart[(ageIndex + "Age:".Length)..].Trim();
                _ = int.TryParse(ageText, out age);
            }
        }

        SplitName(name, out var firstName, out var lastName);
        return new FamilyAttendee
        {
            FullName = name,
            FirstName = firstName,
            LastName = lastName,
            Sex = sex,
            Age = age,
            IsAdult = false
        };
    }

    private static void SplitName(string fullName, out string firstName, out string lastName)
    {
        firstName = string.Empty;
        lastName = string.Empty;
        if (string.IsNullOrWhiteSpace(fullName))
            return;

        var trimmed = fullName.Trim();
        var space = trimmed.IndexOf(' ');
        if (space < 0)
        {
            firstName = trimmed;
            return;
        }

        firstName = trimmed[..space].Trim();
        lastName = trimmed[(space + 1)..].Trim();
    }
}
