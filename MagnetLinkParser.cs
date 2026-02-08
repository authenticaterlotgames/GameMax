using System;
using System.Text.RegularExpressions;

namespace GameDownloader
{
    public class MagnetLinkInfo
    {
        public string Hash { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string FullMagnetLink { get; set; } = string.Empty;
    }

    public static class MagnetLinkParser
    {
        public static MagnetLinkInfo Parse(string magnetLink)
        {
            var info = new MagnetLinkInfo
            {
                FullMagnetLink = magnetLink
            };

            // Extrai o hash (btih)
            var hashMatch = Regex.Match(magnetLink, @"btih:([A-Fa-f0-9]{40})", RegexOptions.IgnoreCase);
            if (hashMatch.Success)
            {
                info.Hash = hashMatch.Groups[1].Value.ToUpper();
            }

            // Extrai o nome (dn parameter)
            var nameMatch = Regex.Match(magnetLink, @"dn=([^&]+)");
            if (nameMatch.Success)
            {
                info.Name = Uri.UnescapeDataString(nameMatch.Groups[1].Value);
            }

            return info;
        }
    }
}
