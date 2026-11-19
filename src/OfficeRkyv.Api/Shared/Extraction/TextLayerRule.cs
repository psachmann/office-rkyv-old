namespace OfficeRkyv.Api.Shared.Extraction;

/// <summary>
/// Decides, for one page of a PDF, whether its text layer is the text of the page or whether the page has to
/// be read by OCR.
/// </summary>
public static class TextLayerRule
{
    /// <summary>
    /// A scan often carries a text layer that holds only a page number or the scanner's stamp, so a layer is
    /// used only when it has this many letters or digits.
    /// </summary>
    public const int MinimumLettersOrDigits = 20;

    /// <summary>True when the page's text layer has at least <see cref="MinimumLettersOrDigits"/> letters or digits.</summary>
    public static bool IsUsable(string? pageText)
    {
        if (pageText is null)
        {
            return false;
        }

        // Stops counting at the minimum, so a long text layer is not scanned to its end.
        return pageText.Where(char.IsLetterOrDigit).Take(MinimumLettersOrDigits).Count() == MinimumLettersOrDigits;
    }
}
