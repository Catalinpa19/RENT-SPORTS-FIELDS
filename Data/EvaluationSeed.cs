using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SportBook.Api.Models;

namespace SportBook.Api.Data;

public static class EvaluationSeed
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(-2, 2)");

        async Task<User> EnsureAccount(UserRole role, string firstName)
        {
            var email = role.ToString().ToLowerInvariant() + "@sportbook.test";
            var password = config[$"Evaluation:{role}Password"];
            if (string.IsNullOrEmpty(password) || password.Length < 16)
                throw new InvalidOperationException("Missing local account password.");
            var existing = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
            if (existing != null)
            {
                if (hasher.VerifyHashedPassword(existing, existing.PasswordHash, password) == PasswordVerificationResult.Failed)
                    throw new InvalidOperationException("An evaluation email is already in use. Existing accounts were left intact.");
                return existing;
            }
            var user = new User { Email = email, Role = role, FirstName = firstName, LastName = "SportBook" };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            return user;
        }

        await EnsureAccount(UserRole.Admin, "Admin");
        var owner = await EnsureAccount(UserRole.Owner, "Dan");
        if (owner.Id == 0)
        {
            void Add(string name, SportType sport, string location, decimal price, string description) =>
                db.Fields.Add(new Field { Owner = owner, Name = name, Sport = sport,
                    Location = location, PricePerHour = price, Description = description });
            Add("Arena Verde", SportType.Football, "Cluj-Napoca, Gheorgheni", 150, "Gazon sintetic, nocturnă și vestiare pentru două echipe.");
            Add("Tenis Club Central", SportType.Tennis, "București, Herăstrău", 80, "Teren de zgură în aer liber, cu bănci la umbră.");
            Add("Padel Point", SportType.Padel, "Brașov, Tractorul", 120, "Teren panoramic pentru meciuri de dublu.");
            Add("Sala Olimpia", SportType.Basketball, "București, Vitan", 180, "Parchet sportiv și două panouri reglabile.");
            Add("Beach Arena", SportType.Volleyball, "Constanța, Mamaia", 90, "Teren cu nisip fin, lângă plajă.");
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
