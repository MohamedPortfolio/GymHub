using System.Text;

namespace GymHub.Utilities
{
    /// <summary>
    /// Builds login usernames for gym admin accounts from the gym name.
    /// Usernames never contain whitespace and only use characters Identity accepts.
    /// </summary>
    public static class GymUserNameHelper
    {
        // Must stay in sync with Identity's UserOptions.AllowedUserNameCharacters (configured in Program.cs).
        // '@' stays allowed for legacy email-shaped accounts (SuperAdmin, seeded customers).
        // Whitespace is intentionally NOT allowed, so usernames like "Hulk Gym" can never be stored again.
        public const string AllowedUserNameCharacters =
            "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+'&(),";

        private const int MaxUserNameLength = 256;

        /// <summary>
        /// Converts a gym name into a base username without spaces: "Hulk Gym" becomes "HulkGym".
        /// Whitespace is removed, '@' becomes '_' (gym usernames are never emails), and any
        /// character Identity does not allow is replaced with '_'.
        /// </summary>
        public static string FromGymName(string? gymName)
        {
            var name = (gymName ?? string.Empty).Trim();
            var builder = new StringBuilder(name.Length);

            foreach (var ch in name)
            {
                if (char.IsWhiteSpace(ch))
                    continue;

                if (ch == '@')
                {
                    builder.Append('_');
                    continue;
                }

                builder.Append(AllowedUserNameCharacters.IndexOf(ch) >= 0 ? ch : '_');
            }

            var userName = builder.ToString();
            if (userName.Length == 0)
                return "Gym";

            return userName.Length > MaxUserNameLength
                ? userName[..MaxUserNameLength]
                : userName;
        }

        /// <summary>
        /// Returns <paramref name="preferred"/> when it is free (or already belongs to
        /// <paramref name="currentUserId"/>); otherwise appends _1, _2, ... until a free
        /// username is found. This keeps gym usernames unique without ever adding spaces.
        /// </summary>
        public static async Task<string> MakeUniqueAsync(
            UserManager<ApplicationUser> userManager,
            string preferred,
            string? currentUserId = null)
        {
            var baseCandidate = preferred.Length > MaxUserNameLength
                ? preferred[..MaxUserNameLength]
                : preferred;

            if (await IsAvailableAsync(userManager, baseCandidate, currentUserId))
                return baseCandidate;

            // Reserve room for the numeric suffix (or the GUID fallback) so the result never exceeds the column limit.
            const int suffixReserve = 40;
            var stem = preferred.Length > MaxUserNameLength - suffixReserve
                ? preferred[..(MaxUserNameLength - suffixReserve)]
                : preferred;

            for (var i = 1; i < 100; i++)
            {
                var candidate = $"{stem}_{i}";
                if (await IsAvailableAsync(userManager, candidate, currentUserId))
                    return candidate;
            }

            return $"{stem}_{Guid.NewGuid():N}";
        }

        private static async Task<bool> IsAvailableAsync(
            UserManager<ApplicationUser> userManager,
            string userName,
            string? currentUserId)
        {
            var owner = await userManager.FindByNameAsync(userName);
            return owner == null || (currentUserId != null && owner.Id == currentUserId);
        }
    }
}
