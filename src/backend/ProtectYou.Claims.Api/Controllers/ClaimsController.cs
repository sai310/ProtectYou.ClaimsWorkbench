using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Application.Contracts;

namespace ProtectYou.Claims.Api.Controllers;

[ApiController]
[Route("api/v1/claims")]
public sealed class ClaimsController(
    IClaimsQueryService queries,
    IClaimStatusService statuses,
    IClaimNotesActivityService notesAndActivity,
    IClaimDocumentsService documents) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery(Name = "q")] string? query,
        [FromQuery] ProtectYou.Claims.Domain.Claims.ClaimStatus? status,
        [FromQuery] ProtectYou.Claims.Domain.Claims.ClaimType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await queries.SearchAsync(new ClaimSearchQuery(query, status, type, page, pageSize), cancellationToken));

    [HttpGet("{claimId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetail(Guid claimId, CancellationToken cancellationToken) =>
        Ok(await queries.GetDetailAsync(claimId, cancellationToken));

    [HttpPatch("{claimId:guid}/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid claimId, [FromBody] UpdateClaimStatusRequest request, CancellationToken cancellationToken)
    {
        var claim = await queries.GetDetailAsync(claimId, cancellationToken);
        return Ok(await statuses.UpdateStatusAsync(claimId, request, claim.AssignedAdjuster, cancellationToken));
    }

    [HttpPost("{claimId:guid}/notes")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddNote(Guid claimId, [FromBody] AddClaimNoteRequest request, CancellationToken cancellationToken)
    {
        var claim = await queries.GetDetailAsync(claimId, cancellationToken);
        var note = await notesAndActivity.AddNoteAsync(claimId, request, claim.AssignedAdjuster, cancellationToken);
        return Created($"/api/v1/claims/{claimId}", note);
    }

    [HttpGet("{claimId:guid}/activity")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetActivity(Guid claimId, CancellationToken cancellationToken) =>
        Ok(await notesAndActivity.GetActivityAsync(claimId, cancellationToken));

    [HttpPost("{claimId:guid}/documents")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> UploadDocument(Guid claimId, [FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
            throw new ApplicationValidationException("A multipart file field named 'file' is required.");
        var claim = await queries.GetDetailAsync(claimId, cancellationToken);
        await using var content = file.OpenReadStream();
        var metadata = new UploadClaimDocumentRequest(file.FileName, file.ContentType, file.Length);
        var document = await documents.UploadAsync(claimId, metadata, content, claim.AssignedAdjuster, cancellationToken);
        return Created($"/api/v1/claims/{claimId}/documents/{document.Id}", document);
    }

    [HttpGet("{claimId:guid}/documents/{documentId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadDocument(Guid claimId, Guid documentId, CancellationToken cancellationToken)
    {
        var stored = await documents.DownloadAsync(claimId, documentId, cancellationToken);
        return File(stored.Content, stored.Metadata.ContentType, stored.Metadata.OriginalFilename);
    }
}
