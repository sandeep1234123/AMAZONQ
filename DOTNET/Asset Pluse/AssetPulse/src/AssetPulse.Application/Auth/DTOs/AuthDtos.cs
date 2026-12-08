namespace AssetPulse.Application.Auth.DTOs;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token, string Username, string FullName, string Role, bool MustChangePassword);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);
