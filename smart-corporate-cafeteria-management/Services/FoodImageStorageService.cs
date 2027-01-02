using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace smart_corporate_cafeteria_management.Services
{
    public class FoodImageStorageService : IFoodImageStorageService
    {
        private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB
        private const int MaxImageDimension = 8000;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        private static readonly byte[] PngSignature =
        {
            0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A
        };

        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FoodImageStorageService> _logger;

        public FoodImageStorageService(
            IWebHostEnvironment environment,
            ILogger<FoodImageStorageService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<FoodImageSaveResult> SaveImageAsync(
            IFormFile file,
            FoodImageFolder folder,
            CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
            {
                return FoodImageSaveResult.Failure("Please select a valid non-empty image file.");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return FoodImageSaveResult.Failure("Image file size cannot exceed 2 MB.");
            }

            // Extension allowlist only — never trust browser-supplied ContentType MIME header.
            string extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return FoodImageSaveResult.Failure("Only JPG, JPEG, PNG, and WEBP images are allowed.");
            }

            // Read bytes into memory (bounded to 2 MB) for signature + structural content validation.
            byte[] data;
            using (var ms = new MemoryStream((int)file.Length))
            {
                await file.CopyToAsync(ms, cancellationToken);
                data = ms.ToArray();
            }

            if (data.Length == 0 || data.Length > MaxFileSizeBytes)
            {
                return FoodImageSaveResult.Failure("Invalid image file size.");
            }

            if (!IsValidImageContent(data, extension))
            {
                return FoodImageSaveResult.Failure(
                    "The uploaded file is not a valid or intact image matching its extension.");
            }

            string subfolderName = GetFolderSegment(folder);
            string webRoot = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                _logger.LogError("WebRootPath is not configured; cannot save uploaded food image.");
                return FoodImageSaveResult.Failure("Image storage is temporarily unavailable.");
            }

            string uploadFolder = Path.Combine(webRoot, "uploads", "food", subfolderName);
            Directory.CreateDirectory(uploadFolder);

            string uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            string fullPath = Path.Combine(uploadFolder, uniqueFileName);
            string relativePath = $"/uploads/food/{subfolderName}/{uniqueFileName}";

            try
            {
                await using var fileStream = new FileStream(
                    fullPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);

                await fileStream.WriteAsync(data, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _logger.LogError(ex, "Failed to persist uploaded food image to {TargetFolder}.", subfolderName);
                return FoodImageSaveResult.Failure("Unable to save the uploaded image. Please try again.");
            }

            return FoodImageSaveResult.Success(relativePath);
        }

        public void TryDeleteImage(string? relativePath, FoodImageFolder folder)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return;
            }

            string normalized = relativePath.Trim();

            // Explicitly refuse static assets under /images/ or any path outside /uploads/food/{subfolder}/.
            string subfolderName = GetFolderSegment(folder);
            string expectedPrefix = $"/uploads/food/{subfolderName}/";

            if (!normalized.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Skipped deletion for unmanaged or out-of-scope image path: {ImagePath} (expected prefix {Prefix}).",
                    normalized,
                    expectedPrefix);
                return;
            }

            string fileName = normalized[expectedPrefix.Length..];

            // Simple filename only — block any directory separators or traversal segments.
            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName != Path.GetFileName(fileName) ||
                fileName.Contains('/') ||
                fileName.Contains('\\') ||
                fileName.Contains(".."))
            {
                _logger.LogWarning("Skipped deletion due to unsafe image filename: {ImagePath}.", normalized);
                return;
            }

            string webRoot = _environment.WebRootPath;
            if (string.IsNullOrWhiteSpace(webRoot))
            {
                _logger.LogWarning("Skipped deletion because WebRootPath is unavailable for {ImagePath}.", normalized);
                return;
            }

            string managedRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", "food", subfolderName));
            string managedRootWithSeparator = managedRoot.EndsWith(Path.DirectorySeparatorChar)
                ? managedRoot
                : managedRoot + Path.DirectorySeparatorChar;

            string targetFullPath = Path.GetFullPath(Path.Combine(managedRoot, fileName));

            if (!targetFullPath.StartsWith(managedRootWithSeparator, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Blocked deletion attempt outside managed folder: {TargetPath}.", targetFullPath);
                return;
            }

            try
            {
                if (File.Exists(targetFullPath))
                {
                    File.Delete(targetFullPath);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Never throw or fail an already-succeeded database update on orphan cleanup error.
                _logger.LogWarning(
                    ex,
                    "Failed to delete orphaned food image file {ImagePath}; database state remains intact.",
                    normalized);
            }
        }

        private static string GetFolderSegment(FoodImageFolder folder) => folder switch
        {
            FoodImageFolder.Categories => "categories",
            FoodImageFolder.Items => "items",
            FoodImageFolder.Ingredients => "ingredients",
            FoodImageFolder.Recipes => "recipes",
            _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, "Unsupported food image folder.")
        };

        private static bool IsValidImageContent(byte[] data, string extension) => extension switch
        {
            ".jpg" or ".jpeg" => IsValidJpeg(data),
            ".png" => IsValidPng(data),
            ".webp" => IsValidWebp(data),
            _ => false
        };

        /// <summary>
        /// Validates JPEG SOI marker, segment structure, SOF frame dimensions (1..8000),
        /// and presence of SOS/image scan data so spoofed FF D8 FF text files are rejected.
        /// </summary>
        private static bool IsValidJpeg(byte[] data)
        {
            if (data.Length < 12 || data[0] != 0xFF || data[1] != 0xD8 || data[2] != 0xFF)
            {
                return false;
            }

            bool hasValidFrame = false;
            bool hasStartOfScan = false;
            int offset = 2;

            while (offset < data.Length - 1)
            {
                if (data[offset] != 0xFF)
                {
                    return false;
                }

                // Skip any fill 0xFF bytes.
                while (offset < data.Length && data[offset] == 0xFF)
                {
                    offset++;
                }

                if (offset >= data.Length)
                {
                    break;
                }

                byte marker = data[offset++];

                // Standalone markers with no length field.
                if (marker == 0xD8 || marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                {
                    continue;
                }

                if (marker == 0xD9) // EOI
                {
                    break;
                }

                if (offset + 2 > data.Length)
                {
                    return false;
                }

                int segmentLength = (data[offset] << 8) | data[offset + 1];
                if (segmentLength < 2 || offset + segmentLength > data.Length)
                {
                    return false;
                }

                // Start Of Frame markers (baseline, extended sequential, progressive, etc.)
                if (marker is 0xC0 or 0xC1 or 0xC2 or 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF)
                {
                    if (segmentLength < 8 || offset + 7 >= data.Length)
                    {
                        return false;
                    }

                    int height = (data[offset + 3] << 8) | data[offset + 4];
                    int width = (data[offset + 5] << 8) | data[offset + 6];
                    if (width <= 0 || height <= 0 || width > MaxImageDimension || height > MaxImageDimension)
                    {
                        return false;
                    }

                    hasValidFrame = true;
                }

                if (marker == 0xDA) // Start Of Scan (compressed image data follows)
                {
                    hasStartOfScan = (offset + segmentLength) < data.Length;
                    break;
                }

                offset += segmentLength;
            }

            return hasValidFrame && hasStartOfScan;
        }

        /// <summary>
        /// Validates PNG signature, IHDR chunk structure/dimensions (1..8000),
        /// valid bit depth/color type, and presence of IEND terminator chunk.
        /// </summary>
        private static bool IsValidPng(byte[] data)
        {
            if (data.Length < 33 || !data.AsSpan(0, 8).SequenceEqual(PngSignature))
            {
                return false;
            }

            // First chunk must be IHDR with length 13.
            uint ihdrLength = ReadUInt32BigEndian(data, 8);
            if (ihdrLength != 13 ||
                data[12] != 'I' || data[13] != 'H' || data[14] != 'D' || data[15] != 'R')
            {
                return false;
            }

            uint width = ReadUInt32BigEndian(data, 16);
            uint height = ReadUInt32BigEndian(data, 20);
            byte bitDepth = data[24];
            byte colorType = data[25];

            if (width == 0 || height == 0 || width > MaxImageDimension || height > MaxImageDimension)
            {
                return false;
            }

            bool validBitDepth = bitDepth is 1 or 2 or 4 or 8 or 16;
            bool validColorType = colorType is 0 or 2 or 3 or 4 or 6;
            if (!validBitDepth || !validColorType)
            {
                return false;
            }

            // Walk chunks to confirm structural integrity and presence of IEND.
            int offset = 8;
            bool foundIend = false;

            while (offset + 12 <= data.Length)
            {
                uint chunkLength = ReadUInt32BigEndian(data, offset);
                if (chunkLength > (uint)(data.Length - offset - 12))
                {
                    return false;
                }

                bool isIend =
                    data[offset + 4] == 'I' &&
                    data[offset + 5] == 'E' &&
                    data[offset + 6] == 'N' &&
                    data[offset + 7] == 'D';

                offset += 12 + (int)chunkLength;

                if (isIend)
                {
                    foundIend = chunkLength == 0;
                    break;
                }
            }

            return foundIend;
        }

        /// <summary>
        /// Validates WEBP RIFF header, declared payload length, WEBP FourCC,
        /// and VP8/VP8L/VP8X chunk dimensions (1..8000).
        /// </summary>
        private static bool IsValidWebp(byte[] data)
        {
            if (data.Length < 20)
            {
                return false;
            }

            if (data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F' ||
                data[8] != 'W' || data[9] != 'E' || data[10] != 'B' || data[11] != 'P')
            {
                return false;
            }

            uint riffSize = ReadUInt32LittleEndian(data, 4);
            if (riffSize < 12 || riffSize + 8 > (uint)data.Length)
            {
                return false;
            }

            // Inspect primary image chunk FourCC.
            string chunkType = System.Text.Encoding.ASCII.GetString(data, 12, 4);
            uint chunkSize = ReadUInt32LittleEndian(data, 16);

            if (chunkSize == 0 || 20 + (long)chunkSize > data.Length)
            {
                return false;
            }

            if (chunkType == "VP8X")
            {
                if (chunkSize < 10 || data.Length < 30) return false;
                int width = 1 + (data[24] | (data[25] << 8) | (data[26] << 16));
                int height = 1 + (data[27] | (data[28] << 8) | (data[29] << 16));
                return width > 0 && height > 0 && width <= MaxImageDimension && height <= MaxImageDimension;
            }

            if (chunkType == "VP8 ")
            {
                if (chunkSize < 10 || data.Length < 30) return false;
                // Check VP8 keyframe start code 0x9D 0x01 0x2A at payload +3..+5.
                if (data[23] != 0x9D || data[24] != 0x01 || data[25] != 0x2A) return false;
                int width = ReadUInt16LittleEndian(data, 26) & 0x3FFF;
                int height = ReadUInt16LittleEndian(data, 28) & 0x3FFF;
                return width > 0 && height > 0 && width <= MaxImageDimension && height <= MaxImageDimension;
            }

            if (chunkType == "VP8L")
            {
                if (chunkSize < 5 || data.Length < 25) return false;
                if (data[20] != 0x2F) return false; // VP8L signature byte
                uint bits = ReadUInt32LittleEndian(data, 21);
                int width = (int)(bits & 0x3FFF) + 1;
                int height = (int)((bits >> 14) & 0x3FFF) + 1;
                return width > 0 && height > 0 && width <= MaxImageDimension && height <= MaxImageDimension;
            }

            return false;
        }

        private static uint ReadUInt32BigEndian(byte[] buffer, int offset) =>
            ((uint)buffer[offset] << 24) |
            ((uint)buffer[offset + 1] << 16) |
            ((uint)buffer[offset + 2] << 8) |
            buffer[offset + 3];

        private static uint ReadUInt32LittleEndian(byte[] buffer, int offset) =>
            buffer[offset] |
            ((uint)buffer[offset + 1] << 8) |
            ((uint)buffer[offset + 2] << 16) |
            ((uint)buffer[offset + 3] << 24);

        private static int ReadUInt16LittleEndian(byte[] buffer, int offset) =>
            buffer[offset] | (buffer[offset + 1] << 8);
    }
}
