using GymHub.Models;

namespace GymHub.Utilities
{
    /// <summary>
    /// Formats governorate, area and street values for display only.
    /// Stored values are never modified, so filters such as "elshoruq" keep matching exactly
    /// while customers always read a consistently cased label.
    /// </summary>
    public static class PlaceNameHelper
    {
        private static readonly Dictionary<Governorate, string> GovernorateLabels = new()
        {
            [Governorate.Cairo] = "Cairo",
            [Governorate.Giza] = "Giza",
            [Governorate.Alexandria] = "Alexandria",
            [Governorate.Qalyubia] = "Qalyubia",
            [Governorate.Aswan] = "Aswan",
            [Governorate.Asyut] = "Asyut",
            [Governorate.Faiyum] = "Faiyum",
            [Governorate.Damietta] = "Damietta",
            [Governorate.Dakahlia] = "Dakahlia",
            [Governorate.AshSharqia] = "Sharqia",
            [Governorate.Beheira] = "Beheira",
            [Governorate.Minya] = "Minya",
            [Governorate.Monufia] = "Monufia",
            [Governorate.NewValley] = "New Valley",
            [Governorate.NorthSinai] = "North Sinai",
            [Governorate.PortSaid] = "Port Said",
            [Governorate.Matruh] = "Matruh",
            [Governorate.Luxor] = "Luxor",
            [Governorate.KafrElSheikh] = "Kafr El Sheikh",
            [Governorate.Ismailia] = "Ismailia",
            [Governorate.Gharbia] = "Gharbia",
            [Governorate.RedSea] = "Red Sea",
            [Governorate.BeniSuef] = "Beni Suef",
            [Governorate.Sohag] = "Sohag",
            [Governorate.Qena] = "Qena",
            [Governorate.SouthSinai] = "South Sinai"
        };

        private static readonly Dictionary<string, string> AreaLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["elshoruq"] = "El Shorouk",
            ["6th of october city"] = "6th of October City",
            ["heliopolis"] = "Heliopolis",
            ["maadi"] = "Maadi",
            ["new cairo"] = "New Cairo",
            ["zamalek"] = "Zamalek",
            ["mit okba"] = "Mit Okba",
            ["mohandessin"] = "Mohandessin",
            ["sheikh zayed city"] = "Sheikh Zayed City",
            ["alexandria"] = "Alexandria"
        };

        private static readonly HashSet<string> MinorWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "of", "the", "and", "el", "al"
        };

        public static string FormatGovernorate(Governorate governorate) =>
            GovernorateLabels.TryGetValue(governorate, out var label) ? label : governorate.ToString();

        public static string FormatArea(string? area)
        {
            var value = (area ?? string.Empty).Trim();
            if (value.Length == 0)
                return string.Empty;

            if (AreaLabels.TryGetValue(value, out var known))
                return known;

            var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < words.Length; i++)
            {
                var word = words[i];
                if (i > 0 && MinorWords.Contains(word))
                {
                    words[i] = word.ToLowerInvariant();
                    continue;
                }

                words[i] = char.ToUpperInvariant(word[0]) + word[1..].ToLowerInvariant();
            }

            return string.Join(' ', words);
        }

        /// <summary>
        /// Builds "Governorate · Area · Street" and skips the area when the street already mentions it.
        /// </summary>
        public static string FormatLocation(Governorate governorate, string? area, string? street = null)
        {
            var governorateLabel = FormatGovernorate(governorate);
            var areaLabel = FormatArea(area);
            var streetText = (street ?? string.Empty).Trim();

            if (streetText.Length > 0)
            {
                // Stored streets are already readable except a few all-lowercase entries ("abdeslaalm").
                if (!streetText.Any(char.IsUpper))
                    streetText = FormatArea(streetText);

                var streetMentionsArea = !string.IsNullOrWhiteSpace(area) &&
                                         streetText.Contains(area.Trim(), StringComparison.OrdinalIgnoreCase);
                return streetMentionsArea || areaLabel.Length == 0
                    ? $"{governorateLabel} · {streetText}"
                    : $"{governorateLabel} · {areaLabel} · {streetText}";
            }

            return areaLabel.Length == 0 ? governorateLabel : $"{governorateLabel} · {areaLabel}";
        }
    }
}
