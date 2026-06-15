namespace IPhoneImporter.Models;

public sealed record DateRangeFilter(string? From, string? To)
{
    public bool Includes(string yearMonth) =>
        (From == null || string.CompareOrdinal(yearMonth, From) >= 0) &&
        (To == null || string.CompareOrdinal(yearMonth, To) <= 0);
}
