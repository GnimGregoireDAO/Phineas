namespace Phineas.Application.Users.Interfaces;

public interface IDevelopmentDataSeeder
{
    Task SeedAsync(Guid ownerUserId, CancellationToken cancellationToken);
}
