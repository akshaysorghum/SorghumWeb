using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sorghum.Api;

namespace Sorghum.Api.Controllers;

[ApiController]
[Route("api/admin/uploads")]
[Authorize(Roles = "SuperAdmin,ContentEditor")]
public sealed class AdminUploadsController(IImageStorage images) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(new { url = await images.SaveAsync(file, cancellationToken) });
        }
        catch (InvalidDataException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
