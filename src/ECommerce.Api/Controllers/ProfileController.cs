using ECommerce.Api.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProfileController : ControllerBase
{
    private readonly IUserService _userService;

    public ProfileController(IUserService userService) => _userService = userService;

    [HttpGet]
    [Authorize(Policy = "NotCourier")]
    public async Task<IActionResult> GetProfile() =>
        Ok(await _userService.GetProfileAsync(User.UserId()));

    [HttpPut]
    [Authorize(Policy = "NotCourier")]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto) =>
        Ok(await _userService.UpdateProfileAsync(User.UserId(), dto));

    [HttpPost("change-password")]
    [Authorize(Policy = "NotCourier")]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await _userService.ChangePasswordAsync(User.UserId(), dto);
        return Ok(new { message = "Sifreniz guncellendi." });
    }
}
