namespace Phineas.Domain.Entities;

public class Role
{
    public required string Name { get; set; }

    public ICollection<AppUser> Users { get; set; } = new HashSet<AppUser>();
}
