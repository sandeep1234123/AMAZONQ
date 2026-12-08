using ProductApp.Application.DTOs;

namespace ProductApp.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginDto loginDto);
}