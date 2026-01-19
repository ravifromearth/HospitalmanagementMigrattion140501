using System;
using System.IO;
using System.Threading.Tasks;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Microsoft.Extensions.Configuration;

namespace HospitalManagement.Infrastructure.Services.S3;

/// <summary>
/// S3 storage service implementation for profile images
/// Uses credentials from ~/.aws/credentials (default credential chain)
/// </summary>
public class S3StorageService : IS3StorageService, IDisposable
{
    private readonly IAmazonS3 _s3Client;
    private readonly string _bucketName;
    private readonly string _profileImagesFolder;
    private readonly string _region;
    private bool _disposed;

    public S3StorageService(IConfiguration configuration)
    {
        // Read configuration
        _bucketName = configuration["AWS:S3:BucketName"] ?? "hospital-management-profile-images";
        _profileImagesFolder = configuration["AWS:S3:ProfileImagesFolder"] ?? "profile-images";
        _region = configuration["AWS:Region"] ?? "ap-south-1";

        // Create S3 client using default credential chain (reads from ~/.aws/credentials)
        var regionEndpoint = RegionEndpoint.GetBySystemName(_region);
        _s3Client = new AmazonS3Client(regionEndpoint);
    }

    /// <inheritdoc />
    public async Task<S3UploadResult> UploadProfileImageAsync(
        Stream fileStream, 
        string fileName, 
        string contentType, 
        int loginId, 
        UserType userType)
    {
        var result = new S3UploadResult();

        try
        {
            // Validate file
            if (fileStream == null || fileStream.Length == 0)
            {
                result.ErrorMessage = "File stream is empty or null";
                return result;
            }

            // Validate content type
            if (!IsValidImageContentType(contentType))
            {
                result.ErrorMessage = $"Invalid content type: {contentType}. Allowed: image/jpeg, image/png";
                return result;
            }

            // Get file extension
            var fileExtension = Path.GetExtension(fileName)?.ToLowerInvariant() ?? ".jpg";
            
            // Generate unique S3 key: profile-images/{userType}/{loginId}/{guid}{extension}
            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
            var s3Key = $"{_profileImagesFolder}/{userType.ToString().ToLower()}/{loginId}/{uniqueFileName}";

            // Upload using TransferUtility for better handling of large files
            using var transferUtility = new TransferUtility(_s3Client);
            
            var uploadRequest = new TransferUtilityUploadRequest
            {
                InputStream = fileStream,
                BucketName = _bucketName,
                Key = s3Key,
                ContentType = contentType,
                CannedACL = S3CannedACL.Private, // Keep private, use pre-signed URLs for access
                Metadata =
                {
                    ["login-id"] = loginId.ToString(),
                    ["user-type"] = userType.ToString(),
                    ["original-filename"] = fileName,
                    ["uploaded-at"] = DateTime.UtcNow.ToString("O")
                }
            };

            await transferUtility.UploadAsync(uploadRequest);

            // Construct S3 URL
            var s3Url = $"https://{_bucketName}.s3.{_region}.amazonaws.com/{s3Key}";

            result.Success = true;
            result.S3Key = s3Key;
            result.S3Url = s3Url;
            result.BucketName = _bucketName;
            result.FileName = fileName;
            result.FileExtension = fileExtension;
            result.ContentType = contentType;
            result.FileSizeBytes = fileStream.Length;

            return result;
        }
        catch (AmazonS3Exception ex)
        {
            result.ErrorMessage = $"S3 error: {ex.Message}";
            return result;
        }
        catch (Exception ex)
        {
            result.ErrorMessage = $"Upload error: {ex.Message}";
            return result;
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetProfileImageUrlAsync(string s3Key, int expirationMinutes = 60)
    {
        try
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = _bucketName,
                Key = s3Key,
                Expires = DateTime.UtcNow.AddMinutes(expirationMinutes)
            };

            var url = await Task.Run(() => _s3Client.GetPreSignedURL(request));
            return url;
        }
        catch (AmazonS3Exception)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<Stream?> DownloadProfileImageAsync(string s3Key)
    {
        try
        {
            var request = new GetObjectRequest
            {
                BucketName = _bucketName,
                Key = s3Key
            };

            var response = await _s3Client.GetObjectAsync(request);
            
            // Copy to memory stream to avoid connection issues
            var memoryStream = new MemoryStream();
            await response.ResponseStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;
            
            return memoryStream;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteProfileImageAsync(string s3Key)
    {
        try
        {
            var request = new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = s3Key
            };

            await _s3Client.DeleteObjectAsync(request);
            return true;
        }
        catch (AmazonS3Exception)
        {
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<bool> ProfileImageExistsAsync(string s3Key)
    {
        try
        {
            var request = new GetObjectMetadataRequest
            {
                BucketName = _bucketName,
                Key = s3Key
            };

            await _s3Client.GetObjectMetadataAsync(request);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
        catch (Exception ex)
        {
            return false;
        }
    }

    private static bool IsValidImageContentType(string contentType)
    {
        var validTypes = new[]
        {
            "image/jpeg",
            "image/jpg",
            "image/png"
        };

        return validTypes.Contains(contentType.ToLowerInvariant());
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _s3Client?.Dispose();
            }
            _disposed = true;
        }
    }
}
