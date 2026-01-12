namespace HospitalManagement.Web.Helpers;

/// <summary>
/// Helper class for generating default avatar URLs based on user ID
/// </summary>
public static class AvatarHelper
{
    private const int TotalAvatars = 8;
    private const string AvatarBasePath = "/images/avatars/avatar-";

    /// <summary>
    /// Gets a deterministic avatar URL based on user ID.
    /// Same ID always returns the same avatar color.
    /// </summary>
    /// <param name="userId">The user's ID (LoginID, PatientID, DoctorID, or StaffID)</param>
    /// <returns>Path to the SVG avatar</returns>
    public static string GetDefaultAvatar(int userId)
    {
        // Use modulo to get consistent avatar for same user
        var avatarNumber = (userId % TotalAvatars) + 1;
        return $"{AvatarBasePath}{avatarNumber}.svg";
    }

    /// <summary>
    /// Gets the avatar URL - returns S3 URL if available, otherwise default avatar
    /// </summary>
    /// <param name="s3Url">The S3 pre-signed URL (can be null)</param>
    /// <param name="userId">The user's ID for default avatar</param>
    /// <returns>Avatar URL to display</returns>
    public static string GetAvatarUrl(string? s3Url, int userId)
    {
        return string.IsNullOrEmpty(s3Url) ? GetDefaultAvatar(userId) : s3Url;
    }

    /// <summary>
    /// Gets initials from a name for avatar fallback
    /// </summary>
    /// <param name="name">Full name</param>
    /// <returns>First two initials</returns>
    public static string GetInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "?";

        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0][0].ToString().ToUpper();

        return $"{parts[0][0]}{parts[^1][0]}".ToUpper();
    }
}
