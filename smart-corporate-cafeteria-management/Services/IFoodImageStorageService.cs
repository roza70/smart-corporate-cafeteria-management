using Microsoft.AspNetCore.Http;

namespace smart_corporate_cafeteria_management.Services
{
    /// <summary>
    /// Isolated subfolders under wwwroot/uploads/food/ managed by IFoodImageStorageService.
    /// Restricts all writes and deletes strictly to these managed directories.
    /// </summary>
    public enum FoodImageFolder
    {
        Categories,
        Items,
        Ingredients,
        Recipes
    }

    public sealed class FoodImageSaveResult
    {
        public bool Succeeded { get; init; }
        public string? RelativePath { get; init; }
        public string? ErrorMessage { get; init; }

        public static FoodImageSaveResult Success(string relativePath) =>
            new() { Succeeded = true, RelativePath = relativePath };

        public static FoodImageSaveResult Failure(string errorMessage) =>
            new() { Succeeded = false, ErrorMessage = errorMessage };
    }

    public interface IFoodImageStorageService
    {
        /// <summary>
        /// Validates an uploaded image (size, extension, binary signature, and structural
        /// header/dimensions — ignoring browser-supplied MIME types) and saves it under
        /// wwwroot/uploads/food/{folder}/ with a unique server-generated GUID filename.
        /// </summary>
        Task<FoodImageSaveResult> SaveImageAsync(
            IFormFile file,
            FoodImageFolder folder,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes a previously uploaded image ONLY if it resides strictly inside
        /// wwwroot/uploads/food/{folder}/. Never deletes static files under wwwroot/images/
        /// or any path outside the managed subfolder. Logs and swallows IO/permission failures
        /// so an already-committed database operation is never rolled back or failed.
        /// </summary>
        void TryDeleteImage(string? relativePath, FoodImageFolder folder);
    }
}
