using ECommerce.Api.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using ECommerce.Api.Extensions;
using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService) => _reviewService = reviewService;

    [HttpPost("products/{productId:guid}")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> Create(Guid productId, [FromBody] CreateReviewDto dto)
    {
        await _reviewService.CreateAsync(User.UserId(), productId, dto);
        return Ok(new { message = "Yorumunuz yayina alindi." });
    }
}
