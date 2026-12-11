using System.Globalization;
using Kiriha.Core.Domain.Models.Entities;

namespace Kiriha.ViewModels.Analytics;

public partial class HistorySectionViewModel
{
    private void AddYearDistribution(IEnumerable<AnimeEntity> completed)
    {
        var groups = completed
            .Where(x => x.StartYear.HasValue)
            .CountBy(x => x.StartYear!.Value)
            .Select(x => new { Year = x.Key, Count = x.Value })
            .OrderByDescending(x => x.Year)
            .Take(12)
            .OrderBy(x => x.Year)
            .ToList();

        var max = groups.Count == 0 ? 1 : groups.Max(x => x.Count);
        foreach (var group in groups)
        {
            YearDistribution.Add(new AnalyticsBar
            {
                Label = group.Year.ToString(),
                Value = group.Count.ToString("N0"),
                Count = group.Count,
                Percent = AnalyticsHelpers.Percent(group.Count, max)
            });
        }
    }

    private void AddReleaseYearTitles(IEnumerable<AnimeEntity> anime)
    {
        var groups = anime
            .GroupBy(x => x.StartYear is > 0 ? x.StartYear : x.AiringDate?.Year)
            .Select(x => new { Year = x.Key, Entries = x.ToList() })
            .OrderByDescending(x => x.Year)
            .ToList();

        var max = groups.Count == 0 ? 1 : groups.Max(x => x.Entries.Count);
        foreach (var group in groups)
        {
            var count = group.Entries.Count;
            var intensity = count / (double)max;
            var alpha = (byte)Math.Round(0x24 + intensity * (0xFF - 0x24));
            ReleaseYearTitles.Add(new AnalyticsBar
            {
                Label = group.Year?.ToString(CultureInfo.InvariantCulture) ?? _localizer.GetLoc("analytics.history.unknown_release_year"),
                Value = count.ToString("N0"),
                Count = count,
                ShareText = _localizer.GetLoc("analytics.history.titles_format", count.ToString("N0")),
                Accent = $"#{alpha:X2}2D7DD2",
                Entries = group.Entries.Select(CreateAnimeHistoryEntry).OrderBy(x => x.Title).ToArray()
            });
        }
    }
}
