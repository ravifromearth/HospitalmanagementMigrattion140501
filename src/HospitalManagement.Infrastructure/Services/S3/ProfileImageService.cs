using System;
using System.IO;
using System.Threading.Tasks;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HospitalManagement.Infrastructure.Services.S3;

/// <summary>
/// Profile image DTO for returning profile image info
/// </summary>
public class ProfileImageDto
{
    public int ImageId { get; set; }
    public int LoginId { get; set; }
    public string S3Key { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string? PreSignedUrl { get; set; }
    public DateTime UploadedAt { get; set; }
}

/// <summary>
/// Interface for profile image service operations
/// </summary>
public interface IProfileImageService
{
    /// <summary>
    /// Uploads and saves a profile image for a user
    /// </summary>
    Task<ProfileImageDto?> UploadProfileImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        int loginId,
        UserType userType);

    /// <summary>
    /// Gets the active profile image for a user with a pre-signed URL
    /// </summary>
    Task<ProfileImageDto?> GetProfileImageAsync(int loginId, int urlExpirationMinutes = 60);

    /// <summary>
    /// Deletes the active profile image for a user (soft delete in DB, removes from S3)
    /// </summary>
    Task<bool> DeleteProfileImageAsync(int loginId);

    /// <summary>
    /// Gets the profile image stream for download
    /// </summary>
    Task<(Stream? stream, string? contentType, string? fileName)?> DownloadProfileImageAsync(int loginId);
}

/// <summary>
/// Service for managing profile images in S3 and database
/// Automatically converts images to WebP and compresses them
/// </summary>
public class ProfileImageService : IProfileImageService
{
    private readonly HospitalDbContext _context;
    private readonly IS3StorageService _s3Service;
    private readonly IImageProcessingService _imageProcessor;
    private readonly ILogger<ProfileImageService> _logger;

    public ProfileImageService(
        HospitalDbContext context,
        IS3StorageService s3Service,
        IImageProcessingService imageProcessor,
        ILogger<ProfileImageService> logger)
    {
        _context = context;
        _s3Service = s3Service;
        _imageProcessor = imageProcessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ProfileImageDto?> UploadProfileImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        int loginId,
        UserType userType)
    {
        try
        {
            // Verify user exists
            var userExists = await _context.LoginTables.AnyAsync(l => l.LoginID == loginId);
            if (!userExists)
            {
                _logger.LogWarning("Cannot upload profile image: LoginID {LoginId} not found", loginId);
                throw new InvalidOperationException($"User with LoginID {loginId} not found in database.");
            }

            // Step 1: Process image - convert to WebP and compress
            _logger.LogInformation("Processing profile image for LoginID: {LoginId}", loginId);
            var processedResult = await _imageProcessor.ProcessImageAsync(
                fileStream, 
                ImageProcessingOptions.ProfilePicture);

            if (!processedResult.Success || processedResult.ProcessedStream == null)
            {
                _logger.LogError("Failed to process image: {Error}", processedResult.ErrorMessage);
                throw new InvalidOperationException($"Image processing failed: {processedResult.ErrorMessage}");
            }

            _logger.LogInformation(
                "Image processed for LoginID {LoginId}: {OriginalSize} bytes → {ProcessedSize} bytes ({Compression:F1}% reduction)",
                loginId, processedResult.OriginalSize, processedResult.ProcessedSize,
                (1 - (double)processedResult.ProcessedSize / processedResult.OriginalSize) * 100);

            // Step 2: Update filename to .webp
            var processedFileName = Path.GetFileNameWithoutExtension(fileName) + processedResult.FileExtension;

            // Step 3: Upload processed image to S3
            var uploadResult = await _s3Service.UploadProfileImageAsync(
                processedResult.ProcessedStream, 
                processedFileName, 
                processedResult.ContentType, 
                loginId, 
                userType);

            // Dispose processed stream
            processedResult.ProcessedStream.Dispose();

            if (!uploadResult.Success)
            {
                _logger.LogError("Failed to upload profile image to S3: {Error}", uploadResult.ErrorMessage);
                throw new InvalidOperationException($"S3 upload failed: {uploadResult.ErrorMessage}");
            }

            // Deactivate existing profile images for this user
            var existingImages = await _context.ProfileImages
                .Where(p => p.LoginID == loginId && p.IsActive)
                .ToListAsync();

            foreach (var img in existingImages)
            {
                img.IsActive = false;
                img.UpdatedAt = DateTime.UtcNow;

                // Optionally delete old image from S3
                await _s3Service.DeleteProfileImageAsync(img.S3Key);
            }

            // Create new profile image record
            var profileImage = new ProfileImage
            {
                LoginID = loginId,
                S3BucketName = uploadResult.BucketName!,
                S3Key = uploadResult.S3Key!,
                FileName = uploadResult.FileName!,
                FileExtension = uploadResult.FileExtension!,
                ContentType = uploadResult.ContentType!,
                FileSizeBytes = uploadResult.FileSizeBytes,
                S3Url = uploadResult.S3Url,
                UploadedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.ProfileImages.Add(profileImage);
            await _context.SaveChangesAsync();

            // Get pre-signed URL
            var preSignedUrl = await _s3Service.GetProfileImageUrlAsync(profileImage.S3Key);

            _logger.LogInformation(
                "Profile image uploaded successfully for LoginID: {LoginId}, ImageID: {ImageId}",
                loginId, profileImage.ImageID);

            return new ProfileImageDto
            {
                ImageId = profileImage.ImageID,
                LoginId = profileImage.LoginID,
                S3Key = profileImage.S3Key,
                FileName = profileImage.FileName,
                ContentType = profileImage.ContentType,
                FileSizeBytes = profileImage.FileSizeBytes,
                PreSignedUrl = preSignedUrl,
                UploadedAt = profileImage.UploadedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile image for LoginID: {LoginId}", loginId);
            throw; // Re-throw to let caller see actual error
        }
    }

    /// <inheritdoc />
    public async Task<ProfileImageDto?> GetProfileImageAsync(int loginId, int urlExpirationMinutes = 60)
    {
        try
        {
            var profileImage = await _context.ProfileImages
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.LoginID == loginId && p.IsActive);

            if (profileImage == null)
            {
                _logger.LogDebug("No active profile image found for LoginID: {LoginId}", loginId);
                return null;
            }

            // Get pre-signed URL
            var preSignedUrl = await _s3Service.GetProfileImageUrlAsync(
                profileImage.S3Key, urlExpirationMinutes);

            return new ProfileImageDto
            {
                ImageId = profileImage.ImageID,
                LoginId = profileImage.LoginID,
                S3Key = profileImage.S3Key,
                FileName = profileImage.FileName,
                ContentType = profileImage.ContentType,
                FileSizeBytes = profileImage.FileSizeBytes,
                PreSignedUrl = preSignedUrl,
                UploadedAt = profileImage.UploadedAt
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting profile image for LoginID: {LoginId}", loginId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteProfileImageAsync(int loginId)
    {
        try
        {
            var profileImage = await _context.ProfileImages
                .FirstOrDefaultAsync(p => p.LoginID == loginId && p.IsActive);

            if (profileImage == null)
            {
                _logger.LogWarning("No active profile image found to delete for LoginID: {LoginId}", loginId);
                return false;
            }

            // Delete from S3
            await _s3Service.DeleteProfileImageAsync(profileImage.S3Key);

            // Soft delete in database
            profileImage.IsActive = false;
            profileImage.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Profile image deleted for LoginID: {LoginId}", loginId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile image for LoginID: {LoginId}", loginId);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<(Stream? stream, string? contentType, string? fileName)?> DownloadProfileImageAsync(int loginId)
    {
        try
        {
            var profileImage = await _context.ProfileImages
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.LoginID == loginId && p.IsActive);

            if (profileImage == null)
            {
                _logger.LogDebug("No active profile image found for download, LoginID: {LoginId}", loginId);
                return null;
            }

            var stream = await _s3Service.DownloadProfileImageAsync(profileImage.S3Key);
            if (stream == null)
            {
                _logger.LogWarning("Profile image file not found in S3 for LoginID: {LoginId}", loginId);
                return null;
            }

            return (stream, profileImage.ContentType, profileImage.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading profile image for LoginID: {LoginId}", loginId);
            return null;
        }
    }
}
