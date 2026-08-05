using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly IEmailSender _email;

    public AuthService(AppDbContext db, IConfiguration config, IEmailSender email)
    {
        _db = db;
        _config = config;
        _email = email;
    }

    private string FrontendUrl => (_config["Frontend:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');

    private static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
            throw new Exception("Email already in use.");

        var user = new User
        {
            Name = dto.Name,
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await SendVerificationEmailAsync(user);

        return new AuthResponseDto(GenerateToken(user), user.Name, user.Email, user.EmailVerified);
    }

    private async Task SendVerificationEmailAsync(User user)
    {
        var old = _db.EmailVerificationTokens.Where(t => t.UserId == user.Id);
        _db.EmailVerificationTokens.RemoveRange(old);

        var token = new EmailVerificationToken
        {
            UserId = user.Id,
            Token = NewToken(),
            ExpiresAt = DateTime.UtcNow.AddHours(48),
        };

        _db.EmailVerificationTokens.Add(token);
        await _db.SaveChangesAsync();

        await _email.SendAsync(
            user.Email, user.Name,
            "Confirmă-ți adresa de email",
            EmailTemplates.EmailVerification(user.Name, $"{FrontendUrl}/verify-email?token={token.Token}"));
    }

    public async Task ResendVerificationAsync(string email)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        // Say nothing about whether the address exists or is already verified.
        if (user is null || user.EmailVerified) return;

        await SendVerificationEmailAsync(user);
    }

    public async Task VerifyEmailAsync(string token)
    {
        var record = await _db.EmailVerificationTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == token)
            ?? throw new Exception("Link de confirmare invalid.");

        if (record.IsUsed) throw new Exception("Linkul a fost deja folosit.");
        if (record.ExpiresAt <= DateTime.UtcNow) throw new Exception("Linkul a expirat. Cere unul nou.");

        record.IsUsed = true;
        record.User.EmailVerified = true;
        await _db.SaveChangesAsync();
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email)
            ?? throw new Exception("Invalid credentials.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new Exception("Invalid credentials.");

        // Checked after the password so this cannot be used to enumerate accounts.
        if (!user.EmailVerified)
            throw new Exception("Confirmă-ți adresa de email înainte de a intra. Verifică inboxul.");

        return new AuthResponseDto(GenerateToken(user), user.Name, user.Email, user.EmailVerified);
    }

    private string GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null) return; // nu revelam daca emailul exista sau nu

        // sterge tokenurile vechi
        var oldTokens = _db.PasswordResetTokens.Where(t => t.UserId == user.Id);
        _db.PasswordResetTokens.RemoveRange(oldTokens);

        var token = new PasswordResetToken
        {
            UserId = user.Id,
            Token = NewToken(),
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        };

        _db.PasswordResetTokens.Add(token);
        await _db.SaveChangesAsync();

        await _email.SendAsync(
            user.Email, user.Name,
            "Resetare parolă TripSplit",
            EmailTemplates.PasswordReset(user.Name, $"{FrontendUrl}/reset-password?token={token.Token}"));
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var resetToken = await _db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == dto.Token && !t.IsUsed);

        if (resetToken == null || resetToken.ExpiresAt < DateTime.UtcNow)
            throw new Exception("Invalid or expired token.");

        resetToken.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        resetToken.IsUsed = true;

        await _db.SaveChangesAsync();
    }
}