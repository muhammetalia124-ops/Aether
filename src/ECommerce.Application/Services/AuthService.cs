using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IJwtService _jwt;
    private readonly IPasswordHasher _hasher;
    private readonly IAttemptTracker _attempts;

    public AuthService(IUnitOfWork uow, IJwtService jwt, IPasswordHasher hasher, IAttemptTracker attempts)
    {
        _uow = uow;
        _jwt = jwt;
        _hasher = hasher;
        _attempts = attempts;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Email) || !dto.Email.Contains('@'))
            throw new ValidationException("Gecerli bir e-posta adresi girin.");
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
            throw new ValidationException("Sifre en az 6 karakter olmalidir.");
        if (string.IsNullOrWhiteSpace(dto.FullName))
            throw new ValidationException("Ad soyad zorunludur.");

        var existing = await _uow.Users.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());
        if (existing != null)
            throw new ConflictException("Bu e-posta adresi ile daha once kayit olunmus.");

        var user = new User
        {
            Email = dto.Email.Trim().ToLowerInvariant(),
            PasswordHash = _hasher.Hash(dto.Password),
            FullName = dto.FullName.Trim(),
            Address = dto.Address,
            Phone = dto.Phone,
            Role = "customer"
        };
        await _uow.Users.AddAsync(user);
        await _uow.SaveChangesAsync();
        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (email.Length > 256)
            throw new UnauthorizedException("E-posta veya sifre hatali.");

        var key = $"login:{email}";
        if (_attempts.GetRemainingLock(key) is { } remaining)
            throw TooManyRequestsException.Locked(remaining);

        var user = await _uow.Users.GetByEmailAsync(email);
        if (user == null || user.Role == "courier" || !user.IsActive || !_hasher.Verify(dto.Password, user.PasswordHash))
        {
            if (_attempts.RegisterFailure(key))
                throw TooManyRequestsException.Locked(_attempts.GetRemainingLock(key) ?? TimeSpan.FromMinutes(15));
            throw new UnauthorizedException("E-posta veya sifre hatali.");
        }

        _attempts.Reset(key);
        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> CourierLoginAsync(LoginDto dto)
    {
        var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
        var key = $"login:{email}";
        if (_attempts.GetRemainingLock(key) is { } remaining) throw TooManyRequestsException.Locked(remaining);
        var user = await _uow.Users.GetByEmailAsync(email);
        if (user == null || user.Role != "courier" || !user.IsActive || !_hasher.Verify(dto.Password, user.PasswordHash))
        {
            if (_attempts.RegisterFailure(key)) throw TooManyRequestsException.Locked(_attempts.GetRemainingLock(key) ?? TimeSpan.FromMinutes(15));
            throw new UnauthorizedException("E-posta veya sifre hatali.");
        }
        _attempts.Reset(key);
        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken)
    {
        // Eski refresh token kullanilir kullanilmaz SILINIR; yerine yenisi uretilir (tek kullanimlik).
        var token = string.IsNullOrWhiteSpace(refreshToken)
            ? null
            : await _uow.RefreshTokens.ConsumeAsync(refreshToken);
        if (token == null)
            throw new UnauthorizedException("Oturum suresi dolmus, tekrar giris yapin.");

        if (!token.User.IsActive || token.User.Role == "courier" || (token.User.Role != "customer" && token.User.Role != "admin"))
            throw new UnauthorizedException("Oturum suresi dolmus, tekrar giris yapin.");
        return await BuildAuthResponseAsync(token.User);
    }

    public Task LogoutAsync(string refreshToken) =>
        string.IsNullOrWhiteSpace(refreshToken)
            ? Task.CompletedTask
            : _uow.RefreshTokens.DeleteAsync(refreshToken);

    private async Task<AuthResponseDto> BuildAuthResponseAsync(User user)
    {
        await _uow.RefreshTokens.DeleteStaleAsync(user.Id);

        var accessToken = _jwt.GenerateAccessToken(user);
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        await _uow.RefreshTokens.AddAsync(refreshToken);
        await _uow.SaveChangesAsync();

        return new AuthResponseDto(accessToken, refreshToken.Token, ToUserDto(user));
    }

    internal static UserDto ToUserDto(User user) =>
        new(user.Id, user.Email, user.FullName, user.Role, user.Address, user.Phone);
}
