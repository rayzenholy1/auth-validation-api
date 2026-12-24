using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace AuthApi;

public record TokenPair(string AccessToken, string RefreshToken, int ExpiresIn);

public class TokenService(SymmetricSecurityKey key, ISessionRepository sessions, UserManager<Member> users)
{
    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<TokenPair> Issue(Member user)
    {
        var now = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        foreach (var role in await users.GetRolesAsync(user))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var jwt = new JwtSecurityToken("AuthApi", "AuthClient", claims, now, now.AddHours(1),
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        await sessions.Add(new Session { TokenHash = Hash(refresh), UserId = user.Id, Expires = now.AddDays(7) });
        return new TokenPair(new JwtSecurityTokenHandler().WriteToken(jwt), refresh, 3600);
    }

    public async Task<TokenPair> Refresh(string token)
    {
        var id = await sessions.Consume(Hash(token));
        return await Issue(await users.FindByIdAsync(id) ?? throw new UnauthorizedAppException());
    }
}
