using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AuthApi;

[ApiController, Route("api/auth")]
public class AuthController(UserManager<Member> users, TokenService tokens, ISessionRepository sessions) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAppException();

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (await users.FindByEmailAsync(dto.Email) != null)
            throw new ConflictException("Ця адреса вже зареєстрована");

        var user = new Member { Email = dto.Email, UserName = dto.UserName, Age = dto.Age!.Value };
        var result = await users.CreateAsync(user, dto.Password);
        if (result.Errors.Any(e => e.Code.StartsWith("Duplicate")))
            throw new ConflictException("Ім’я або адресу вже зайнято");
        if (!result.Succeeded) throw new ArgumentException(result.Errors.First().Description);
        return CreatedAtAction(nameof(Me), new { user.Id, user.Email, user.UserName });
    }

    [HttpPost("login")]
    public async Task<TokenPair> Login(LoginDto dto)
    {
        var user = await users.FindByEmailAsync(dto.Email);
        if (user == null || !await users.CheckPasswordAsync(user, dto.Password))
            throw new UnauthorizedAppException();
        return await tokens.Issue(user);
    }

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await users.FindByIdAsync(UserId) ?? throw new UnauthorizedAppException();
        return Ok(new { user.Id, user.UserName, user.Email, user.Age });
    }

    [HttpPost("refresh")]
    public Task<TokenPair> Refresh(TokenDto dto) => tokens.Refresh(dto.RefreshToken);

    [Authorize, HttpPost("revoke")]
    public async Task<IActionResult> Revoke(TokenDto dto)
    {
        await sessions.Revoke(UserId, TokenService.Hash(dto.RefreshToken));
        return NoContent();
    }

    [Authorize, HttpPost("revoke-all")]
    public async Task<IActionResult> RevokeAll()
    {
        await sessions.Revoke(UserId);
        return NoContent();
    }
}
