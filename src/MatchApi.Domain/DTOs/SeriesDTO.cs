using System;
using System.Collections.Generic;

namespace MatchApi.Domain.DTOs;

public class SeriesDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid SportId { get; set; }

    public string SportName { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Venue { get; set; }
    public string? Format { get; set; }
    public SeriesBracketDto? Bracket { get; set; }

    public List<SeriesTeamDto> Teams { get; set; } = new();
}

public record SeriesBracketDto(int TotalRounds, List<SeriesBracketRoundDto> Rounds,
    Guid? ChampionTeamId = null, bool IsComplete = false);

public record SeriesBracketRoundDto(int RoundNumber, string Name, Guid[] FixtureIds, Guid[] ByeTeamIds);

public class SeriesTeamDto
{
    public Guid TeamId { get; set; }

    public string TeamName { get; set; } = string.Empty;
}
