using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ELearning.Application.DTOs.Auth;
using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace ELearning.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _context;
    private readonly IEmailSenderService _emailSenderService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUnitOfWork unitOfWork, IConfiguration configuration, AppDbContext context, IEmailSenderService emailSenderService, ILogger<AuthService> logger)
    {
        _unitOfWork = unitOfWork;
        _configuration = configuration;
        _context = context;
        _emailSenderService = emailSenderService;
        _logger = logger;
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Organization)
                .Include(u => u.Role)
                    .ThenInclude(r => r.RolePermissions)
                    .ThenInclude(rp => rp.Permission)
                .FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);
            if (user == null)
                return null;

            if (!VerifyPassword(dto.Password, user.PasswordHash))
                return null;
            return GenerateAuthResponse(user);
        }
        catch (Exception ex)
        { 
            string error=ex.Message.ToString();
            return null;
        }
        
    }

    public async Task<AuthResponseDto?> RegisterAsync(RegisterDto dto)
    {
        var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            return null;

        // Get the Trainee role
        var traineeRole = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Name == "Trainee");

        if (traineeRole == null)
            throw new InvalidOperationException("Trainee role not found. Please run database seeding.");

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = HashPassword(dto.Password),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            RoleId = traineeRole.Id,
            Role = traineeRole,
            IsActive = true
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        return GenerateAuthResponse(user);
    }

    public Task<bool> ValidateTokenAsync(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"],
                ValidateLifetime = true
            }, out _);

            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    public async Task<AuthResponseDto?> ImpersonateAsync(Guid userId, string? currentUserRole, string? currentUserOrgId)
    {
        var user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
                .ThenInclude(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);

        if (user == null)
            return null;

        // SuperAdmin can impersonate anyone
        // Admin can only impersonate users in their organization
        if (currentUserRole != "SuperAdmin")
        {
            if (currentUserOrgId == null)
                return null;

            var orgId = Guid.Parse(currentUserOrgId);
            if (user.OrganizationId != orgId)
                return null;

            // Admin cannot impersonate other admins or SuperAdmins
            if (user.Role.Name == "Admin" || user.Role.Name == "SuperAdmin")
                return null;
        }

        return GenerateAuthResponse(user);
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Organization)
                .FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);

            if (user == null)
            {
                // Don't reveal if user exists - always return true
                return true;
            }

            // Generate secure reset token
            var resetToken = GenerateSecureToken();
            user.PasswordResetToken = resetToken;
            user.PasswordResetTokenExpiry = DateTime.UtcNow.AddHours(1);

            await _context.SaveChangesAsync();

            // Build reset link
            var frontendUrl = _configuration["Frontend:Url"] ?? "http://localhost:4200";
            var resetLink = $"{frontendUrl}/reset-password?token={resetToken}";

            var organizationName = user.Organization?.Name ?? "E-Learning Platform";

            await _emailSenderService.SendPasswordResetEmailAsync(
                user.Email,
                user.FullName,
                resetLink,
                organizationName,
                user.OrganizationId
            );
            _logger.LogInformation("Password reset email sent to {Email}", user.Email);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ForgotPasswordAsync failed for {Email}", dto.Email);
            throw new Exception($"ForgotPassword Error: {ex.Message} | Inner: {ex.InnerException?.Message}");
        }
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u =>
                u.PasswordResetToken == dto.Token &&
                u.PasswordResetTokenExpiry > DateTime.UtcNow &&
                u.IsActive);

        if (user == null)
        {
            return false;
        }

        // Update password
        user.PasswordHash = HashPassword(dto.NewPassword);
        user.PasswordResetToken = null;
        user.PasswordResetTokenExpiry = null;
        user.MustChangePassword = false;

        await _context.SaveChangesAsync();

        return true;
    }

    private static string GenerateSecureToken()
    {
        var bytes = new byte[32];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    private AuthResponseDto GenerateAuthResponse(User user)
    {
        var permissions = user.Role.RolePermissions
            .Select(rp => rp.Permission.Name)
            .ToList();

        var token = GenerateJwtToken(user, permissions);
        var expiration = DateTime.UtcNow.AddHours(24);

        return new AuthResponseDto
        {
            Token = token,
            Expiration = expiration,
            User = new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                FullName = user.FullName,
                Role = user.Role.Name,
                RoleId = user.RoleId,
                OrganizationId = user.OrganizationId,
                OrganizationName = user.Organization?.Name,
                OrganizationLogoUrl = user.Organization?.LogoUrl,
                MustChangePassword = user.MustChangePassword,
                Permissions = permissions
            }
        };
    }

    private string GenerateJwtToken(User user, List<string> permissions)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role.Name),
            new Claim("RoleId", user.RoleId.ToString())
        };

        // Add organization claim if user has one
        if (user.OrganizationId.HasValue)
        {
            claims.Add(new Claim("OrganizationId", user.OrganizationId.Value.ToString()));
        }

        // Add permission claims
        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}
