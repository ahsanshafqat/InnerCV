using InnerCV.Application.Features.Cvs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnerCV.WebApi.Controllers;

/// <summary>
/// Publicly accessible CV viewer endpoint.
/// Strictly returns PublicCvResponse — private ratings, weak points, strong points, and improvement tips are NEVER exposed here.
/// </summary>
[ApiController]
[Route("api/v1/public/cvs")]
public sealed class PublicCvsController(ICvService cvService) : ControllerBase
{
    [HttpGet("{slug}")]
    [AllowAnonymous]
    public async Task<ActionResult<PublicCvResponse>> GetBySlug(string slug, CancellationToken ct)
    {
        return Ok(await cvService.GetPublicBySlugAsync(slug, ct));
    }
}
