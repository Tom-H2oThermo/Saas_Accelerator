using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Marketplace.SaaS.Accelerator.DataAccess.Context;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.SaaS.Accelerator.CustomerSite.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[EnableCors("ExcelAddinCorsPolicy")]
public class LicenseController : ControllerBase
{
    private readonly SaasKitContext _dbContext;

    public LicenseController(SaasKitContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("check")]
    public async Task<IActionResult> CheckLicense()
    {
        // Extract email/UPN from the Entra ID Bearer token
        var userEmail = User.FindFirstValue("preferred_username")
                     ?? User.FindFirstValue(ClaimTypes.Email)
                     ?? User.FindFirstValue(ClaimTypes.Upn);

        if (string.IsNullOrWhiteSpace(userEmail))
        {
            return Unauthorized(new { isLicensed = false, message = "User email claim missing from token." });
        }

        var normalizedEmail = userEmail.Trim().ToLowerInvariant();

        // Query SaaS Accelerator database for an active ("Subscribed") plan
        var activeSubscription = await _dbContext.Subscriptions
            .Include(s => s.User)
            .Where(s => s.User != null
                     && s.User.EmailAddress.ToLower() == normalizedEmail
                     && s.SubscriptionStatus == "Subscribed")
            .Select(s => new
            {
                s.AmpsubscriptionId,
                s.AmpplanId,
                s.SubscriptionStatus
            })
            .FirstOrDefaultAsync();

        if (activeSubscription == null)
        {
            return Ok(new
            {
                isLicensed = false,
                message = "No active subscription found."
            });
        }

        return Ok(new
        {
            isLicensed = true,
            planId = activeSubscription.AmpplanId,
            subscriptionId = activeSubscription.AmpsubscriptionId
        });
    }
}
