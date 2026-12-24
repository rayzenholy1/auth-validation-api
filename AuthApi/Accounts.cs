using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuthApi;

public class RegisterDto
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, StringLength(64, MinimumLength = 8)] public string Password { get; set; } = "";
    [Required, Compare(nameof(Password))] public string ConfirmPassword { get; set; } = "";
    [Required, Range(13, 120)] public int? Age { get; set; }
    [Required, StringLength(20, MinimumLength = 3), RegularExpression("^[A-Za-z0-9_]+$")]
    public string UserName { get; set; } = "";
}

public class LoginDto
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public record TokenDto([Required] string RefreshToken);
public class Member : IdentityUser
{
    public int Age { get; set; }
}

public class Session
{
    [Key] public required string TokenHash { get; init; }
    public required string UserId { get; init; }
    public DateTime Expires { get; init; }
}

public class AuthDb(DbContextOptions<AuthDb> options) : IdentityDbContext<Member>(options)
{
    public DbSet<Session> Sessions => Set<Session>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Member>().HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.Entity<Session>().HasOne<Member>().WithMany().HasForeignKey(x => x.UserId);
    }
}
