using System;
using System.IO;
using System.Threading.Tasks;

namespace HospitalManagement.Infrastructure.Services.S3;

/// <summary>
/// S3 profile image upload result
/// </summary>
public class S3UploadResult
{
    public bool Success { get; set; }
    public string? S3Key { get; set; }
    public string? S3Url { get; set; }
    public string? BucketName { get; set; }
    public string? FileName { get; set; }
    public string? FileExtension { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// User type for organizing profile images in S3
/// </summary>
public enum UserType
{
    Patient = 1,
    Doctor = 2,
    Admin = 3
}

/// <summary>
/// Interface for S3 storage operations for profile images
/// </summary>
public interface IS3StorageService
{
    /// <summary>
    /// Uploads a profile image to S3
    /// </summary>
    /// <param name="fileStream">The file stream to upload</param>
    /// <param name="fileName">Original file name</param>
    /// <param name="contentType">MIME content type</param>
    /// <param name="loginId">User's LoginID</param>
    /// <param name="userType">Type of user (Patient/Doctor/Admin)</param>
    /// <returns>Upload result with S3 key and URL</returns>
    Task<S3UploadResult> UploadProfileImageAsync(
        Stream fileStream, 
        string fileName, 
        string contentType, 
        int loginId, 
        UserType userType);

    /// <summary>
    /// Gets a pre-signed URL for downloading a profile image
    /// </summary>
    /// <param name="s3Key">The S3 object key</param>
    /// <param name="expirationMinutes">URL expiration time in minutes</param>
    /// <returns>Pre-signed URL or null if not found</returns>
    Task<string?> GetProfileImageUrlAsync(string s3Key, int expirationMinutes = 60);

    /// <summary>
    /// Downloads a profile image from S3
    /// </summary>
    /// <param name="s3Key">The S3 object key</param>
    /// <returns>Stream containing the image data or null if not found</returns>
    Task<Stream?> DownloadProfileImageAsync(string s3Key);

    /// <summary>
    /// Deletes a profile image from S3
    /// </summary>
    /// <param name="s3Key">The S3 object key</param>
    /// <returns>True if deleted successfully</returns>
    Task<bool> DeleteProfileImageAsync(string s3Key);

    /// <summary>
    /// Checks if a profile image exists in S3
    /// </summary>
    /// <param name="s3Key">The S3 object key</param>
    /// <returns>True if exists</returns>
    Task<bool> ProfileImageExistsAsync(string s3Key);
}
