using System.Text.RegularExpressions;

namespace OfficeRkyv.FunctionalTests;

/// <summary>
/// The addresses a test waits for, as patterns. Each has a time limit, so a pattern that goes wrong cannot hang a test.
/// </summary>
internal static class PageAddress
{
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(5);

    /// <summary>An address that ends with <c>/inbox</c>.</summary>
    public static Regex Inbox() => new("/inbox$", RegexOptions.None, MatchTimeout);

    /// <summary>An address that ends with <paramref name="address"/>.</summary>
    public static Regex Ending(string address) => new($"{Regex.Escape(address)}$", RegexOptions.None, MatchTimeout);
}
