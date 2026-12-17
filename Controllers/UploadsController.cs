
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportBook.Api.Services;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Owner,Admin")]
public class UploadsController : ControllerBase
{
    private const long MaxFileSize = ImageFilter.MaxBytes;

    private readonly IWebHostEnvironment _environment;

    public UploadsController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    [HttpPost]
    [RequestSizeLimit(MaxFileSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileSize)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "A file is required."
            });
        }

        if (file.Length > MaxFileSize)
        {
            return BadRequest(new
            {
                message = "Maximum allowed file size is 12 MB."
            });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        using var input = file.OpenReadStream();
        var content = ImageFilter.Clean(input, extension);
        if (content == null)
            return BadRequest(new { message = "Imagine JPG sau PNG invalidă. Limita este de 12 megapixeli." });

        var uploadDirectory = Path.Combine(
            _environment.ContentRootPath,
            "uploads");

        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}.jpg";
        var filePath = Path.Combine(uploadDirectory, fileName);

        await System.IO.File.WriteAllBytesAsync(
            filePath,
            content,
            cancellationToken);

        return Ok(new
        {
            message = "File uploaded successfully.",
            fileName,
            size = content.Length
        });
    }
}
