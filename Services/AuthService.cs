using System.Security.Cryptography;
using System.Text;
using CoFarmer.Data;
using CoFarmer.Entities;
using CoFarmer.Interfaces;
using CoFarmer.Models.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoFarmer.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly PasswordHasher<User> _passwordHasher = new();

    public AuthService(ApplicationDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<AuthResult> ValidateLoginAsync(LoginRequestDto dto)
    {
        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.FarmProjects)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail);

        if (user == null)
        {
            return new AuthResult(false, "Email atau kata sandi tidak sesuai.");
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return new AuthResult(false, "Email atau kata sandi tidak sesuai.");
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            await _db.SaveChangesAsync();
        }

        var defaultProjectId = user.FarmProjects
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => (Guid?)p.Id)
            .FirstOrDefault();

        return new AuthResult(true, User: user, DefaultProjectId: defaultProjectId);
    }

    public async Task<AuthResult> RegisterUserAsync(RegisterRequestDto dto)
    {
        var expectedApiKey = _config["Security:RegistrationApiKey"];
        if (string.IsNullOrWhiteSpace(expectedApiKey) ||
            !AreKeysEqual(dto.RegistrationApiKey.Trim(), expectedApiKey))
        {
            return new AuthResult(
                Succeeded: false,
                ErrorMessage: "Kode API Key pendaftaran tidak valid. Hubungi administrator.",
                ErrorField: nameof(dto.RegistrationApiKey));
        }

        var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
        var emailExists = await _db.Users.AnyAsync(u => u.Email == normalizedEmail);
        if (emailExists)
        {
            return new AuthResult(
                Succeeded: false,
                ErrorMessage: "Email ini sudah terdaftar. Silakan masuk.",
                ErrorField: nameof(dto.Email));
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = normalizedEmail,
            TelegramPairingCode = await GenerateUniquePairingCodeAsync(),
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return new AuthResult(true, User: user);
    }

    private static bool AreKeysEqual(string provided, string expected)
    {
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }

    private async Task<string> GenerateUniquePairingCodeAsync()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        while (true)
        {
            var suffix = new char[5];
            for (int i = 0; i < suffix.Length; i++)
            {
                suffix[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
            }

            var code = $"FARM-{new string(suffix)}";
            var exists = await _db.Users.AnyAsync(u => u.TelegramPairingCode == code);
            if (!exists) return code;
        }
    }
}