using System;
using System.Collections.Generic;
using System.Text;
using MatchApi.Domain.Common;

namespace MatchApi.Domain.Entities;

public class Series : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Venue { get; set; }
    public string? Format { get; set; }
    public string? BracketJson { get; set; }
    public Guid? BracketRevision { get; set; }

    public Guid SportId { get; set; }
    public Sport Sport { get; set; } = null!;

    public ICollection<SeriesTeam> SeriesTeams { get; set; }
        = new List<SeriesTeam>();

    public ICollection<Fixture> Fixtures { get; set; }
        = new List<Fixture>();
}
