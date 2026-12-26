using System.Text.RegularExpressions;
using GymHub.Models;
using GymHub.ViewModel;

namespace GymHub.Utilities
{
    /// <summary>
    /// Validation and normalisation helpers for a gym's extra phones, addresses and gallery images.
    /// </summary>
    public static class GymContactHelper
    {
        public const int MaxAdditionalPhones = 5;
        public const int MaxAdditionalAddresses = 5;
        public const int MaxSubImages = 10;
        private const int MaxPhoneLength = 25;

        private static readonly Regex PhonePattern = new(@"^[0-9+\-\s()]{6,25}$", RegexOptions.Compiled);

        public static List<string> NormalizePhones(IEnumerable<string?>? phones, string? primaryPhone)
        {
            var primary = primaryPhone?.Trim() ?? string.Empty;
            var result = new List<string>();
            if (phones == null)
                return result;

            foreach (var raw in phones)
            {
                var phone = raw?.Trim();
                if (string.IsNullOrEmpty(phone))
                    continue;
                if (string.Equals(phone, primary, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (result.Any(p => string.Equals(p, phone, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (result.Count >= MaxAdditionalPhones)
                    break;
                result.Add(phone);
            }

            return result;
        }

        public static List<GymAddressInputVM> NormalizeAddresses(IEnumerable<GymAddressInputVM>? addresses)
        {
            var result = new List<GymAddressInputVM>();
            if (addresses == null)
                return result;

            foreach (var raw in addresses)
            {
                if (raw == null)
                    continue;

                var city = raw.City?.Trim();
                var street = raw.Street?.Trim();
                if (string.IsNullOrEmpty(city) && string.IsNullOrEmpty(street))
                    continue;

                if (result.Count >= MaxAdditionalAddresses)
                    break;

                result.Add(new GymAddressInputVM
                {
                    Governorate = Enum.IsDefined(raw.Governorate) ? raw.Governorate : Governorate.Cairo,
                    City = city ?? string.Empty,
                    Street = string.IsNullOrWhiteSpace(street) ? null : street
                });
            }

            return result;
        }

        /// <summary>
        /// Validates the additional contact fields. Returns user-friendly error messages
        /// (empty when everything is valid).
        /// </summary>
        public static List<string> Validate(GymContactFieldsVM? contact, int existingRemainingSubImages)
        {
            var errors = new List<string>();
            if (contact == null)
                return errors;

            // Additional phones.
            var phones = (contact.AdditionalPhones ?? new List<string?>())
                .Select(p => p?.Trim())
                .Where(p => !string.IsNullOrEmpty(p))
                .Select(p => p!)
                .ToList();

            if (phones.Count > MaxAdditionalPhones)
                errors.Add($"You can add up to {MaxAdditionalPhones} additional phone numbers.");

            foreach (var phone in phones)
            {
                if (phone.Length > MaxPhoneLength || !PhonePattern.IsMatch(phone))
                {
                    errors.Add($"\"{phone}\" is not a valid phone number. Use digits, spaces, +, - or parentheses (6-{MaxPhoneLength} characters).");
                }
            }

            // Additional addresses (rows with no city and no street are ignored).
            var addresses = (contact.AdditionalAddresses ?? new List<GymAddressInputVM>())
                .Where(a => a != null && (!string.IsNullOrWhiteSpace(a.City) || !string.IsNullOrWhiteSpace(a.Street)))
                .ToList();

            if (addresses.Count > MaxAdditionalAddresses)
                errors.Add($"You can add up to {MaxAdditionalAddresses} additional addresses.");

            foreach (var address in addresses)
            {
                if (string.IsNullOrWhiteSpace(address.City))
                    errors.Add("Each additional address needs a city / area.");
                else if (address.City.Trim().Length > 100)
                    errors.Add("Address city / area must not exceed 100 characters.");

                if (!string.IsNullOrWhiteSpace(address.Street) && address.Street.Trim().Length > 200)
                    errors.Add("Address street must not exceed 200 characters.");
            }

            // Gallery images.
            var newFiles = (contact.SubImageFiles ?? new List<IFormFile>())
                .Where(f => f is not null && f.Length > 0)
                .ToList();

            foreach (var file in newFiles)
            {
                if (!ImageUploadHelper.TryValidate(file, out var fileError))
                    errors.Add($"Gallery image \"{file.FileName}\": {fileError}");
            }

            if (existingRemainingSubImages + newFiles.Count > MaxSubImages)
            {
                errors.Add($"A gym can have up to {MaxSubImages} gallery images in total ({existingRemainingSubImages} kept + {newFiles.Count} new).");
            }

            return errors;
        }
    }
}
