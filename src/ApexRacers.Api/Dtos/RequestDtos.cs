namespace ApexRacers.Api.Dtos;

public record RegisterRequest(string Email, string Password);
public record LoginRequest(string Email, string Password);
public record UpdateProfileRequest(string DisplayName, long? IRacingCustomerId = null, string? ThemePreference = null, string? CurrentPassword = null);
public record RequestEmailChangeRequest(string NewEmail, string? CurrentPassword = null);
public record ConfirmEmailRequest(Guid UserId, string Token);
public record ConfirmEmailChangeRequest(Guid UserId, string NewEmail, string Token);
public record UpdateRoleRequest(string Role);
public record UpdateThemeRequest(string ThemePreference);
public record AdminUpdateUserRoleRequest(string Role);

/// <summary>An Admin starting an account deletion for a User who asked by email (#635).</summary>
public record AdminRequestAccountDeletionRequest(string? Reason);

/// <summary>
/// An Admin applying a Field Exclusion for a Driver who asked by email (#636):
/// <see cref="RequestedAt"/> is when they asked, and <see cref="Note"/> is required.
/// </summary>
public record AdminApplyFieldExclusionRequest(long CustomerId, DateTimeOffset RequestedAt, string? Note);
public record CreateFeatureFlagRequest(string Key, string Name, string? Description, bool IsEnabled, string MinimumRole);
public record UpdateFeatureFlagRequest(string Name, string? Description, bool IsEnabled, string MinimumRole);
public record RefreshRequest(string RefreshToken);
public record RevokeRequest(string RefreshToken);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record RequestAccountDeletionRequest(string? CurrentPassword, string? ConfirmEmail);
public record CancelDeletionLinkRequest(Guid RequestId, string? Token);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Email, string Token, string NewPassword);
public record AddRivalRequest(long CustId, string? DisplayName = null);

public sealed record ScopedDriverReferenceRequest(string? Reference);
public sealed record DriverWithdrawalRequest(Guid OperationId, string Scope);
