namespace TaskManager.API.DTOs;

public record UserDto(
    int Id,
    string Name,
    string Email,
    DateTime CreatedAt
);

public record RegisterDto(
    string Name,
    string Email,
    string Password
);

public record LoginDto(
    string Email,
    string Password
);

public record AuthResponseDto(
    string Token,
    UserDto User
);