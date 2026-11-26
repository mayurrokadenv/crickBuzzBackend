using MatchApi.Domain.Common;

namespace MatchApi.Domain.Entities;

public class Team : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public Guid SportId { get; set; }

    public Sport Sport { get; set; } = null!;   

    public string ColorHex { get; set; } = string.Empty;
    public string? Format { get; set; }

    public ICollection<Player> Players { get; set; } = new List<Player>();

    public static Team Create(string name, Guid sportId, string colorHex)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Team name is required.");

        if (string.IsNullOrWhiteSpace(colorHex))
            throw new InvalidOperationException("Team color is required.");

        return new Team
        {
            Name = name,
            SportId = sportId,
            ColorHex = colorHex
        };
    }
}
