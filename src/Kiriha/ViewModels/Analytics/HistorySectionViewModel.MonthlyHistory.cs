using Kiriha.Core.Domain.Models.Entities;

namespace Kiriha.ViewModels.Analytics;

public partial class HistorySectionViewModel
{
    private void AddMonthlyHistory(IReadOnlyCollection<AnimeEntity> completed)
    {
        var monthGroups = completed
            .GroupBy(x => x.DateCompleted is { Year: > 1900 } date ? (date.Year, date.Month) : (Year: 0, Month: 0))
            .ToDictionary(x => x.Key, x => x.ToList());
        if (monthGroups.Remove((0, 0), out var undated))
        {
            UndatedCompletions = new AnalyticsBar
            {
                Label = _localizer.GetLoc("analytics.history.unknown_completion_date"),
                Value = _localizer.GetLoc("analytics.history.undated_completions", undated.Count),
                ShareText = _localizer.GetLoc(CompletionCountFormatKey, undated.Count),
                Count = undated.Count,
                Entries = undated.Select(CreateAnimeHistoryEntry).OrderBy(x => x.Title).ToArray()
            };
        }

        HasMonthlyHistory = monthGroups.Count > 0;
        if (!HasMonthlyHistory) return;

        var max = Math.Max(1, monthGroups.Values.Max(x => x.Count));
        var now = DateTime.UtcNow;
        var minYear = Math.Min(monthGroups.Keys.Min(x => x.Year), now.Year);
        var maxYear = Math.Max(monthGroups.Keys.Max(x => x.Year), now.Year);
        var monthHeaders = MonthHeaders;

        var isLightTheme = Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Light;

        for (var year = maxYear; year >= minYear; year--)
        {
            var row = new AnalyticsMonthlyHistoryRow { Year = year };
            for (var month = 1; month <= 12; month++)
            {
                var monthLabel = month >= 1 && month <= 12 && monthHeaders.Count >= month
                    ? monthHeaders[month - 1]
                    : month.ToString();

                monthGroups.TryGetValue((year, month), out var entries);
                var count = entries?.Count ?? 0;
                var mean = entries?
                    .Select(x => x.UserScore ?? 0)
                    .Where(x => x > 0)
                    .DefaultIfEmpty()
                    .Average() ?? 0;
                var intensity = count == 0 ? 0 : count / (double)max;
                var isHighIntensity = intensity >= 0.48;
                var alpha = count == 0
                    ? (byte)0x10
                    : (byte)Math.Round(0x32 + intensity * (0xFF - 0x32));

                var cell = new AnalyticsMonthlyHistoryCell
                {
                    Month = month,
                    MonthName = $"{monthLabel} {year}",
                    Count = count,
                    Alpha = count == 0 ? 0.06 : 0.22 + count / (double)max * 0.78,
                    Fill = $"#{alpha:X2}2D7DD2",
                    IsHighIntensity = isHighIntensity,
                    TextColor = isHighIntensity
                        ? "#FFFFFFFF"
                        : (isLightTheme ? "#FF1F2937" : "#FFE5E7EB"),
                    IsCurrentMonth = year == now.Year && month == now.Month,
                    Tooltip = mean > 0
                        ? $"{monthLabel} {year} — {_localizer.GetLoc("analytics.history.completed_avg", count, mean.ToString("0.00"))}"
                        : $"{monthLabel} {year} — {_localizer.GetLoc("analytics.history.completed_count", count)}"
                };

                if (entries != null)
                {
                    foreach (var entry in entries.Select(CreateAnimeHistoryEntry).OrderBy(x => x.Title))
                    {
                        cell.Entries.Add(entry);
                    }
                }

                row.Months.Add(cell);
            }

            MonthlyHistory.Add(row);
        }
    }
}
