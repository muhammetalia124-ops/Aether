using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IAttemptTracker _attempts;

    public UserService(IUnitOfWork uow, IPasswordHasher hasher, IAttemptTracker attempts)
    {
        _uow = uow;
        _hasher = hasher;
        _attempts = attempts;
    }

    public async Task<UserDto> GetProfileAsync(Guid userId)
    {
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new NotFoundException("Kullanici bulunamadi.");
        return AuthService.ToUserDto(user);
    }

    public async Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            throw new ValidationException("Ad soyad zorunludur.");
        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new NotFoundException("Kullanici bulunamadi.");
        user.FullName = dto.FullName.Trim();
        user.Address = dto.Address;
        user.Phone = dto.Phone;
        await _uow.SaveChangesAsync();
        return AuthService.ToUserDto(user);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
            throw new ValidationException("Yeni sifre en az 6 karakter olmalidir.");
        var key = $"password:{userId}";
        if (_attempts.GetRemainingLock(key) is { } remaining)
            throw TooManyRequestsException.Locked(remaining);

        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new NotFoundException("Kullanici bulunamadi.");
        if (!_hasher.Verify(dto.CurrentPassword, user.PasswordHash))
        {
            if (_attempts.RegisterFailure(key))
                throw TooManyRequestsException.Locked(_attempts.GetRemainingLock(key) ?? TimeSpan.FromMinutes(15));
            throw new ValidationException("Mevcut sifre hatali.");
        }

        _attempts.Reset(key);
        user.PasswordHash = _hasher.Hash(dto.NewPassword);
        await _uow.SaveChangesAsync();
    }
}
