namespace Telo.Sim.Core;

/// <summary>Small helpers for putting content's titles into sentences.</summary>
public static class Words
{
    /// <summary>
    /// A title in the middle of a sentence: its first letter lowered, the rest as written ("Tune the TV aerial" → "tune the TV
    /// aerial", never "tv"); a title that starts with an acronym ("ADSL modem") is left alone.
    /// </summary>
    public static string Mid(string title) =>
        title.Length == 0 || (title.Length > 1 && char.IsUpper(title[1])) ? title : char.ToLowerInvariant(title[0]) + title[1..];
}
