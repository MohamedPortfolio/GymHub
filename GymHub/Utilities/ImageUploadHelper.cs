namespace GymHub.Utilities
{
    /// <summary>
    /// Validates uploaded images by extension, size, and magic bytes before saving them.
    /// Only safe, non-executable image extensions are accepted.
    /// </summary>
    public static class ImageUploadHelper
    {
        public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        public const string DefaultImageName = "Default.png";

        private static readonly Dictionary<string, (string ContentType, Func<ReadOnlySpan<byte>, bool> IsValid)> AllowedExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = ("image/jpeg", IsJpeg),
                [".jpeg"] = ("image/jpeg", IsJpeg),
                [".png"] = ("image/png", IsPng),
                [".webp"] = ("image/webp", IsWebP)
            };

        public static bool TryValidate(IFormFile? file, out string error)
        {
            error = string.Empty;

            // No file uploaded is valid because images are optional.
            if (file is null || file.Length == 0)
                return true;

            if (file.Length > MaxFileSizeBytes)
            {
                error = $"Image size must not exceed {MaxFileSizeBytes / (1024 * 1024)} MB.";
                return false;
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.TryGetValue(extension, out var rule))
            {
                error = "Only JPG, PNG, and WebP images are allowed.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(file.ContentType) ||
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                error = "Only image files are allowed.";
                return false;
            }

            if (file.Length < 12)
            {
                error = "The uploaded file is not a valid image.";
                return false;
            }

            try
            {
                using var stream = file.OpenReadStream();
                Span<byte> header = stackalloc byte[12];
                stream.ReadExactly(header);

                if (!rule.IsValid(header))
                {
                    error = "The uploaded file content does not match a supported image format.";
                    return false;
                }
            }
            catch
            {
                error = "Unable to read the uploaded file.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Validates and saves the image with a random file name. Returns the generated file name.
        /// Throws <see cref="InvalidOperationException"/> if the file is invalid.
        /// </summary>
        public static async Task<string> SaveAsync(
            IFormFile file,
            string folderPath,
            CancellationToken cancellationToken = default)
        {
            if (!TryValidate(file, out var error))
                throw new InvalidOperationException(error);

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension == ".jpeg")
                extension = ".jpg";

            var fileName = $"{Guid.NewGuid():N}{extension}";
            Directory.CreateDirectory(folderPath);
            var filePath = Path.Combine(folderPath, fileName);

            try
            {
                await using var stream = new FileStream(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    useAsync: true);

                await file.CopyToAsync(stream, cancellationToken);
                return fileName;
            }
            catch
            {
                Delete(folderPath, fileName);
                throw;
            }
        }

        public static void Delete(string folderPath, string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName.Equals(DefaultImageName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var safeName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeName))
                return;

            var filePath = Path.Combine(folderPath, safeName);
            try
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }
            catch (IOException)
            {
                // Best-effort cleanup; leftover files do not affect correctness.
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort cleanup; leftover files do not affect correctness.
            }
        }

        private static bool IsJpeg(ReadOnlySpan<byte> header) =>
            header.Length >= 3 &&
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF;

        private static bool IsPng(ReadOnlySpan<byte> header) =>
            header.Length >= 8 &&
            header[0] == 0x89 &&
            header[1] == 0x50 &&
            header[2] == 0x4E &&
            header[3] == 0x47 &&
            header[4] == 0x0D &&
            header[5] == 0x0A &&
            header[6] == 0x1A &&
            header[7] == 0x0A;

        private static bool IsWebP(ReadOnlySpan<byte> header) =>
            header.Length >= 12 &&
            header[0] == (byte)'R' &&
            header[1] == (byte)'I' &&
            header[2] == (byte)'F' &&
            header[3] == (byte)'F' &&
            header[8] == (byte)'W' &&
            header[9] == (byte)'E' &&
            header[10] == (byte)'B' &&
            header[11] == (byte)'P';
    }
}
