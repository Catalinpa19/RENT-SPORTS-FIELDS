
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SportBook.Api.Services;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SportBook.Api.Data;
using SportBook.Api.DTOs.Auth;
using SportBook.Api.Models;

namespace SportBook.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;

    public AuthController(
        AppDbContext context,
        IPasswordHasher<User> passwordHasher,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register(
        RegisterDto dto,
        CancellationToken cancellationToken)
    {
        var captchaValid = await VerifyCaptcha(
            dto.CaptchaToken,
            cancellationToken);

        if (!captchaValid)
        {
            return BadRequest(new
            {
                message = "CAPTCHA verification failed."
            });
        }

        var email = dto.Email.Trim().ToLowerInvariant();

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == email, cancellationToken);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "An account with this email already exists."
            });
        }

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            Role = UserRole.Customer,
            OwnerRequest = dto.RequestOwner ? OwnerRequestState.Pending : OwnerRequestState.None
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            dto.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(GenerateToken(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(
        LoginDto dto,
        CancellationToken cancellationToken)
    {
        var captchaValid = await VerifyCaptcha(
            dto.CaptchaToken,
            cancellationToken);

        if (!captchaValid)
        {
            return BadRequest(new
            {
                message = "CAPTCHA verification failed."
            });
        }

        var email = dto.Email.Trim().ToLowerInvariant();

        var user = await _context.Users
            .FirstOrDefaultAsync(
                u => u.Email == email,
                cancellationToken);

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                message = "Invalid email or password."
            });
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                dto.Password);

            await _context.SaveChangesAsync(cancellationToken);
        }

        return Ok(GenerateToken(user));
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("owner-request")]
    public async Task<IActionResult> RequestOwner([FromServices] ICurrentUserService current)
    {
        var user = await _context.Users.SingleAsync(u => u.Id == current.UserId);
        if (user.Role != UserRole.Customer) return Forbid();
        user.OwnerRequest = OwnerRequestState.Pending;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("owner-request")]
    public async Task<IActionResult> OwnerRequest([FromServices] ICurrentUserService current)
    {
        var state = await _context.Users.Where(u => u.Id == current.UserId)
            .Select(u => u.OwnerRequest).SingleAsync();
        return Ok(new { ownerRequest = state.ToString() });
    }

    private async Task<bool> VerifyCaptcha(
        string token,
        CancellationToken cancellationToken)
    {
        var secret = _configuration["Captcha:SecretKey"];

        if (string.IsNullOrWhiteSpace(secret) ||
            string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var client = _httpClientFactory.CreateClient();

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["secret"] = secret,
                ["response"] = token
            });

        using var response = await client.PostAsync(
            "https://challenges.cloudflare.com/turnstile/v0/siteverify",
            content,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
            return false;

        await using var stream = await response.Content.ReadAsStreamAsync(
            cancellationToken);

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: cancellationToken);

        var expectedHost = _configuration["Captcha:Hostname"];
        if (!string.IsNullOrWhiteSpace(expectedHost) &&
            (!document.RootElement.TryGetProperty("hostname", out var hostname) ||
             !string.Equals(hostname.GetString(), expectedHost, StringComparison.OrdinalIgnoreCase)))
            return false;

        return document.RootElement.TryGetProperty(
            "success",
            out var success) &&
            success.ValueKind == JsonValueKind.True;
    }

    private AuthResponseDto GenerateToken(User user)
    {
        var key = _configuration["Jwt:Key"]!;
        var issuer = _configuration["Jwt:Issuer"]!;
        var audience = _configuration["Jwt:Audience"]!;

        var expiresAt = DateTime.UtcNow.AddHours(2);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.GivenName, user.FirstName),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));

        var credentials = new SigningCredentials(
            signingKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role.ToString(),
            OwnerRequest = user.OwnerRequest.ToString(),
            ExpiresAt = expiresAt
        };
    }
}
