using System.Text.Encodings.Web;

namespace BashOrg.Web.Services;

public static class QuoteTextFormatter
{
    public static string ToHtml(string value)
    {
        var normalized = value.Replace("\r\n", "\n").Replace("\r", "\n");
        var encoded = string.Join('\n', normalized.Split('\n').Select(HtmlEncoder.Default.Encode));
        return encoded.Replace("  ", "&nbsp; ", StringComparison.Ordinal);
    }
}
