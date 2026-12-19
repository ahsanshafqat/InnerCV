using FluentValidation;
using InnerCV.Application.Common.Exceptions;
using InnerCV.Application.Common.Interfaces;
using InnerCV.Application.Evaluation;
using InnerCV.Application.Features.Cvs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InnerCV.WebApi.Controllers;

[ApiController]
[Route("api/v1/cvs")]
public sealed class CvsController(
    ICvService cvService,
    ICvAutoFixService autoFixService,
    ICurrentUserService currentUser,
    IValidator<ImportLinkedInRequest> importValidator,
    IValidator<UpsertCvRequest> upsertValidator) : ControllerBase
{
    /// <summary>
    /// Imports a LinkedIn profile link (with optional pasted LinkedIn text), builds a structured CV draft,
    /// and returns a private CV evaluation (strong points, weak points, and improvement steps).
    /// </summary>
    [HttpPost("import-linkedin")]
    [AllowAnonymous]
    public async Task<ActionResult<LinkedInImportPreviewResponse>> ImportLinkedIn(
        [FromBody] ImportLinkedInRequest request,
        CancellationToken ct)
    {
        var validation = await importValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new ValidationAppException("Invalid LinkedIn import request.", validation.ToDictionary());
        }

        return Ok(await cvService.ImportFromLinkedInAsync(request, currentUser.UserId, ct));
    }

    /// <summary>
    /// Imports an official LinkedIn 'Save to PDF' file (Profile.pdf) for 100% complete extraction of
    /// Work Experience, University/Education, Skills, Certifications, Contact, and Summary.
    /// </summary>
    [HttpPost("import-linkedin-pdf")]
    [AllowAnonymous]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<LinkedInImportPreviewResponse>> ImportLinkedInPdf(
        [FromForm] IFormFile file,
        [FromForm] string? linkedInUrl,
        [FromForm] string? templateKey,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationAppException("Please select a LinkedIn PDF file to upload.");
        }

        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only PDF files exported from LinkedIn ('Save to PDF') are supported.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await cvService.ImportFromLinkedInPdfAsync(stream, linkedInUrl, templateKey, currentUser.UserId, ct));
    }

    /// <summary>
    /// Evaluates an in-progress CV draft privately without saving.
    /// </summary>
    [HttpPost("evaluate-draft")]
    [AllowAnonymous]
    public async Task<ActionResult<PrivateEvaluationResponse>> EvaluateDraft(
        [FromBody] UpsertCvRequest request,
        CancellationToken ct)
    {
        var validation = await upsertValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new ValidationAppException("Invalid CV data.", validation.ToDictionary());
        }

        return Ok(await cvService.EvaluateDraftAsync(request));
    }

    /// <summary>
    /// Generates a Before → After CV auto-fix proposal. Uses Gemini AI ONLY when enabled by Admin with a configured key;
    /// otherwise runs 100% locally via the Built-In Rule Engine.
    /// </summary>
    [HttpPost("auto-fix")]
    [AllowAnonymous]
    public async Task<ActionResult<AutoFixCvResponse>> AutoFix([FromBody] AutoFixCvRequest request, CancellationToken ct)
    {
        return Ok(await autoFixService.ApplyAutoFixAsync(request.Draft, request.FixCode, ct));
    }

    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<CvListItemResponse>>> GetMine(CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        return Ok(await cvService.GetMineAsync(userId, ct));
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<OwnerCvDetailResponse>> GetById(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        return Ok(await cvService.GetOwnedByIdAsync(id, userId, currentUser.IsAdmin, ct));
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<OwnerCvDetailResponse>> Create([FromBody] UpsertCvRequest request, CancellationToken ct)
    {
        var validation = await upsertValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new ValidationAppException("Please review the CV fields.", validation.ToDictionary());
        }

        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        var created = await cvService.CreateAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<OwnerCvDetailResponse>> Update(Guid id, [FromBody] UpsertCvRequest request, CancellationToken ct)
    {
        var validation = await upsertValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            throw new ValidationAppException("Please review the CV fields.", validation.ToDictionary());
        }

        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        return Ok(await cvService.UpdateAsync(id, userId, currentUser.IsAdmin, request, ct));
    }

    /// <summary>
    /// Saves or clears the user's uploaded CV profile picture directly in the database.
    /// </summary>
    [HttpPut("{id:guid}/photo")]
    [Authorize]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<object>> UpdatePhoto(Guid id, [FromBody] UpdateCvPhotoRequest request, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        var savedPhoto = await cvService.UpdatePhotoAsync(id, userId, currentUser.IsAdmin, request.PhotoUrl, ct);
        return Ok(new { photoUrl = savedPhoto });
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        await cvService.DeleteAsync(id, userId, currentUser.IsAdmin, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/evaluate")]
    [Authorize]
    public async Task<ActionResult<PrivateEvaluationResponse>> ReEvaluate(Guid id, CancellationToken ct)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedAppException("Authentication required.");
        return Ok(await cvService.ReEvaluateAsync(id, userId, currentUser.IsAdmin, ct));
    }
}
