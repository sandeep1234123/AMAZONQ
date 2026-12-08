namespace AssetPulse.Application.Auth.DTOs;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token, string Username, string FullName, string Role,
    bool MustChangePassword, List<string> Permissions);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);
public record MeResponse(long UserId, string Username, string FullName, string Role,
    List<string> Permissions, List<string> AllowedMenuKeys);
