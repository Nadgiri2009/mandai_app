using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Mandai.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace Mandai.Api.Services;

public sealed class TokenService(IConfiguration configuration)
{
    public TokenResponse Issue(int userId, int employeeSerialNo, string fullName, string roleName)
    {
        var now = DateTime.UtcNow;
        var accessExpiry = now.AddMinutes(configuration.GetValue("Jwt:AccessTokenMinutes", 15));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("employeeSerialNo", employeeSerialNo.ToString()),
            new Claim(ClaimTypes.Name, fullName),
            new Claim(ClaimTypes.Role, roleName)
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            configuration["Jwt:Issuer"] ?? "Mandai.Api",
            configuration["Jwt:Audience"] ?? "Mandai.Mobile",
            claims, now, accessExpiry, credentials);
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), refresh,
            new AuthenticatedUserDto(userId, employeeSerialNo, fullName, "", roleName, [], []));
    }

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    public static string HashOtp(string otp) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(otp)));

    public static bool VerifyOtp(string expectedHash, string otp)
    {
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        var actual = Encoding.UTF8.GetBytes(HashOtp(otp));
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
