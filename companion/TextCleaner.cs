using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TheUnseenBanner.Companion
{
    /// <summary>
    /// Single defensive cleanup point for every string before it reaches Tolk.
    /// Malformed markup, pathological regex input or a future cleanup bug must
    /// never suppress speech: on any failure, the original text is returned.
    /// </summary>
    internal static class TextCleaner
    {
        private static readonly TimeSpan RegexTimeout = TimeSpan.FromMilliseconds(50);
        private const RegexOptions CommonOptions =
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

        private static readonly Regex BbCodeImage = new(
            @"\[img(?:=[^\]]*)?\].*?\[/img\]",
            CommonOptions | RegexOptions.Singleline,
            RegexTimeout);

        // tooltip_nav.js replaces known image-only labels with semantic markers
        // after reading the rendered DOM. Resolve those markers here, the single
        // cleanup point, so every added word remains localizable through L10n.
        private static readonly Regex TooltipIcon = new(
            @"\[\[ub-icon:([a-z0-9_-]+)\]\]",
            CommonOptions,
            RegexTimeout);

        // The mod appends [[ub-troops:N]] to the name of a party whose map label shows
        // its troop count ("Brigand Raiders (8)" on screen). Worded here, like the icon
        // markers above, so the phrase lives in L10n and not in the Squirrel hook.
        private static readonly Regex TroopCount = new(
            @"\[\[ub-troops:(\d+)\]\]",
            CommonOptions,
            RegexTimeout);

        // [[ub-fighting:A<tab>B]] follows the name of a party locked in a battle on the
        // world map, carrying who it is fighting (the swords sprite vanilla draws over
        // it). Tab-separated because the label also travels inside "|", ";" and ","
        // packed fields. Resolved before whitespace is normalized, which would eat the tabs.
        private static readonly Regex Fighting = new(
            @"\[\[ub-fighting:([^\]]*)\]\]",
            CommonOptions,
            RegexTimeout);

        private static readonly Regex BbCodeParagraph = new(
            @"\[(?:/?p(?:=[^\]]*)?|br)\]",
            CommonOptions,
            RegexTimeout);

        private static readonly Regex BbCodeFormatting = new(
            @"\[/?(?:color|i|b)(?:=[^\]]*)?\]",
            CommonOptions,
            RegexTimeout);

        // <br> and <p> both mark a line/paragraph boundary. XBBCODE wraps event
        // and origin descriptions in <p class="...">...</p>, so these must become
        // newlines, not vanish — otherwise paragraphs run together when spoken.
        private static readonly Regex HtmlBreak = new(
            @"<br\s*/?>|</?p\b[^>]*>",
            CommonOptions,
            RegexTimeout);

        // Deliberately a whitelist of tags the UI could plausibly emit, not
        // <[^>]+>: game text contains literal angle brackets, and a catch-all
        // silently eats them along with the words in between.
        private static readonly Regex HtmlTag = new(
            @"</?(?:div|span|font|img|strong|em)\b[^>]*>",
            CommonOptions,
            RegexTimeout);

        private static readonly Regex HorizontalWhitespace = new(
            @"[\t\f\v ]+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant,
            RegexTimeout);

        private static readonly Regex WhitespaceAroundNewline = new(
            @"[\t ]*\n[\t ]*",
            RegexOptions.Compiled | RegexOptions.CultureInvariant,
            RegexTimeout);

        private static readonly Regex ExcessBlankLines = new(
            @"\n{3,}",
            RegexOptions.Compiled | RegexOptions.CultureInvariant,
            RegexTimeout);

        internal static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            try
            {
                // No HtmlDecode here: un-escaping belongs to the transport that
                // did the escaping (LogBridge, for log.html). Decoding twice
                // would turn escaped angle brackets back into apparent markup.
                string cleaned = BbCodeImage.Replace(text, " ");
                cleaned = TooltipIcon.Replace(cleaned,
                    match => L10n.T("tooltip.icon." + match.Groups[1].Value));
                cleaned = TroopCount.Replace(cleaned,
                    match => L10n.F("world.party.troops", match.Groups[1].Value));
                cleaned = Fighting.Replace(cleaned, match =>
                {
                    string opponents = JoinOpponents(match.Groups[1].Value);
                    return opponents.Length == 0
                        ? L10n.T("world.party.fighting.unknown")
                        : L10n.F("world.party.fighting", opponents);
                });
                cleaned = BbCodeParagraph.Replace(cleaned, "\n");
                cleaned = BbCodeFormatting.Replace(cleaned, "");
                cleaned = HtmlBreak.Replace(cleaned, "\n");
                cleaned = HtmlTag.Replace(cleaned, "");
                cleaned = cleaned.Replace("\r\n", "\n", StringComparison.Ordinal);
                cleaned = cleaned.Replace('\r', '\n');
                cleaned = cleaned.Replace('\u00a0', ' ');
                cleaned = HorizontalWhitespace.Replace(cleaned, " ");
                cleaned = WhitespaceAroundNewline.Replace(cleaned, "\n");
                cleaned = ExcessBlankLines.Replace(cleaned, "\n\n");
                return cleaned.Trim();
            }
            catch
            {
                return text;
            }
        }

        /// <summary>The opponents of a party in battle, packed tab-separated by the mod,
        /// as one spoken list: "A", "A and B", "A, B and C". The joiners live in L10n so a
        /// translation can change them. Empty when the mod could not name anyone.</summary>
        internal static string JoinOpponents(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return string.Empty;
            var names = new List<string>();
            foreach (string n in packed.Split('\t'))
            {
                string name = n.Trim();
                if (name.Length > 0) names.Add(name);
            }
            if (names.Count == 0) return string.Empty;
            if (names.Count == 1) return names[0];
            string head = string.Join(L10n.T("world.party.fighting.separator"),
                names.GetRange(0, names.Count - 1));
            return L10n.F("world.party.fighting.last", head, names[names.Count - 1]);
        }
    }
}
