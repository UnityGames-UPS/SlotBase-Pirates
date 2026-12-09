using System.Globalization;
using System.Text;
using TMPro;

/// <summary>
/// Writes numbers with a TMP number sprite asset (sprites named "0".."9" and "dot").
/// One shared rule for every sprite-font number in the game.
/// </summary>
public static class SpriteFontNumber
{
    public static string ToTags(double value, string format = "0.00")
    {
        string plain = value.ToString(format, CultureInfo.InvariantCulture);
        var sb = new StringBuilder(plain.Length * 18);
        foreach (char ch in plain)
        {
            if (ch >= '0' && ch <= '9') sb.Append("<sprite name=\"").Append(ch).Append("\">");
            else if (ch == '.') sb.Append("<sprite name=\"dot\">");
        }
        return sb.ToString();
    }

    /// Sets the text as sprites when the TMP has a sprite asset, otherwise as plain text.
    public static void Set(TMP_Text text, double value, string format = "0.00")
    {
        if (text == null) return;
        text.text = text.spriteAsset != null
            ? ToTags(value, format)
            : value.ToString(format, CultureInfo.InvariantCulture);
    }
}
