using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/payment")]
public sealed class PaymentController : ControllerBase
{
    [HttpGet("mode")]
    public IActionResult GetMode([FromServices] IPaymentService payment) => Ok(new { mode = payment.Mode });
}
