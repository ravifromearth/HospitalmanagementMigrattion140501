using System;
using System.IO;
using System.Threading.Tasks;
using HospitalManagement.Infrastructure.Data.Scaffolded.Context;
using HospitalManagement.Infrastructure.Data.Scaffolded.DbModels;
using Microsoft.EntityFrameworkCore;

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

    public ProfileImageService(
        HospitalDbContext context,
        IS3StorageService s3Service,
        IImageProcessingService imageProcessor)
    {
        _context = context;
        _s3Service = s3Service;
        _imageProcessor = imageProcessor;
    }

    /// <inheritdoc />
    public async Task<ProfileImageDto?> UploadProfileImageAsync(
        Stream fileStream,
        string fileName,
        string contentType,
        int loginId,
        UserType userType)
    {
        // Verify user exists
        var userExists = await _context.LoginTables.AnyAsync(l => l.LoginID == loginId);
        if (!userExists)
        {
            throw new InvalidOperationException($"User with LoginID {loginId} not found in database.");
        }

        // Step 1: Process image and validate format
        var processedResult = await _imageProcessor.ProcessImageAsync(
            fileStream,
            ImageProcessingOptions.ProfilePicture);

        if (!processedResult.Success || processedResult.ProcessedStream == null)
        {
            throw new InvalidOperationException($"Image processing failed: {processedResult.ErrorMessage}");
        }

        // Step 2: Update filename to validated extension
        var processedFileName = Path.GetFileNameWithoutExtension(fileName) + processedResult.FileExtension;

        // Step 3: Upload processed image to S3
        var uploadResult = await _s3Service.UploadProfileImageAsync(
            processedResult.ProcessedStream,
            processedFileName,
            processedResult.ContentType,
            loginId,
            userType);

        processedResult.ProcessedStream.Dispose();

        if (!uploadResult.Success)
        {
            throw new InvalidOperationException($"S3 upload failed: {uploadResult.ErrorMessage}");
        }

        // Hard delete existing profile images for this user (table must contain only one record)
        var existingImages = await _context.ProfileImages
            .Where(p => p.LoginID == loginId)
            .ToListAsync();

        foreach (var img in existingImages)
        {
            await _s3Service.DeleteProfileImageAsync(img.S3Key);
        }

        if (existingImages.Count > 0)
        {
            _context.ProfileImages.RemoveRange(existingImages);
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

    /// <inheritdoc />
    public async Task<ProfileImageDto?> GetProfileImageAsync(int loginId, int urlExpirationMinutes = 60)
    {
        var profileImage = await _context.ProfileImages
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.LoginID == loginId && p.IsActive);

        if (profileImage == null)
        {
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

    /// <inheritdoc />
    public async Task<bool> DeleteProfileImageAsync(int loginId)
    {
        var profileImages = await _context.ProfileImages
            .Where(p => p.LoginID == loginId)
            .ToListAsync();

        if (profileImages.Count == 0)
        {
            return false;
        }

        foreach (var image in profileImages)
        {
            await _s3Service.DeleteProfileImageAsync(image.S3Key);
        }

        _context.ProfileImages.RemoveRange(profileImages);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <inheritdoc />
    public async Task<(Stream? stream, string? contentType, string? fileName)?> DownloadProfileImageAsync(int loginId)
    {
        var profileImage = await _context.ProfileImages
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.LoginID == loginId && p.IsActive);

        if (profileImage == null)
        {
            return null;
        }

        var stream = await _s3Service.DownloadProfileImageAsync(profileImage.S3Key);
        if (stream == null)
        {
            return null;
        }

        return (stream, profileImage.ContentType, profileImage.FileName);
    }
}
