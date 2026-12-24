using Microsoft.EntityFrameworkCore;

namespace AuthApi;

public interface ISessionRepository
{
    Task Add(Session session);
    Task<string> Consume(string hash);
    Task Revoke(string userId, string? hash = null);
}

public class SessionRepository(AuthDb db) : ISessionRepository
{
    public async Task Add(Session session)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
    }

    public async Task<string> Consume(string hash)
    {
        var query = db.Sessions.Where(s => s.TokenHash == hash && s.Expires > DateTime.UtcNow);
        var userId = await query.Select(s => s.UserId).SingleOrDefaultAsync();
        if (userId == null || await query.ExecuteDeleteAsync() != 1)
            throw new UnauthorizedAppException();
        return userId;
    }

    public async Task Revoke(string userId, string? hash = null)
    {
        var query = db.Sessions.Where(s => s.UserId == userId);
        if (hash != null) query = query.Where(s => s.TokenHash == hash);
        var removed = await query.ExecuteDeleteAsync();
        if (hash != null && removed == 0) throw new KeyNotFoundException("Сесію не знайдено");
    }
}
