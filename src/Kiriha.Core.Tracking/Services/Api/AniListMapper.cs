using System.Text.Json;
using Kiriha.Core.Domain.Constants;
using Kiriha.Core.Domain.Models.Entities;

namespace Kiriha.Core.Tracking.Api;

public static class AniListMapper
{
    public static AnimeEntity MapMediaToAnimeEntity(JsonElement media)
    {
        var idMal = media.TryGetProperty("idMal", out var malProp) && malProp.ValueKind == JsonValueKind.Number && malProp.TryGetInt32(out var parsedMal)
            ? parsedMal
            : 0;

        var aniListId = media.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.Number && idProp.TryGetInt32(out var parsedId)
            ? parsedId
            : 0;

        // If MAL ID is available, use it as the primary Id so it seamlessly matches MAL and Shikimori.
        // Otherwise fallback to AniList ID.
        var primaryId = idMal > 0 ? idMal : aniListId;

        string? english = null;
        string? romaji = null;
        string? native = null;
        string title = string.Empty;
        if (media.TryGetProperty("title", out var titleObj) && titleObj.ValueKind == JsonValueKind.Object)
        {
            english = titleObj.TryGetProperty("english", out var en) && en.ValueKind == JsonValueKind.String ? en.GetString() : null;
            romaji = titleObj.TryGetProperty("romaji", out var ro) && ro.ValueKind == JsonValueKind.String ? ro.GetString() : null;
            native = titleObj.TryGetProperty("native", out var na) && na.ValueKind == JsonValueKind.String ? na.GetString() : null;

            title = !string.IsNullOrEmpty(romaji) ? romaji : (!string.IsNullOrEmpty(english) ? english : native ?? string.Empty);
        }

        string? coverUrl = null;
        if (media.TryGetProperty("coverImage", out var coverObj) && coverObj.ValueKind == JsonValueKind.Object)
        {
            if (coverObj.TryGetProperty("extraLarge", out var xl) && xl.ValueKind == JsonValueKind.String)
                coverUrl = xl.GetString();
            else if (coverObj.TryGetProperty("large", out var lg) && lg.ValueKind == JsonValueKind.String)
                coverUrl = lg.GetString();
        }

        string? synopsis = media.TryGetProperty("description", out var descProp) && descProp.ValueKind == JsonValueKind.String
            ? descProp.GetString()
            : null;

        int totalEpisodes = media.TryGetProperty("episodes", out var epProp) && epProp.ValueKind == JsonValueKind.Number && epProp.TryGetInt32(out var eps)
            ? eps
            : 0;

        int chapters = media.TryGetProperty("chapters", out var chProp) && chProp.ValueKind == JsonValueKind.Number && chProp.TryGetInt32(out var ch)
            ? ch
            : 0;

        int volumes = media.TryGetProperty("volumes", out var volProp) && volProp.ValueKind == JsonValueKind.Number && volProp.TryGetInt32(out var vol)
            ? vol
            : 0;

        string? meanScore = null;
        if (media.TryGetProperty("averageScore", out var avgScoreProp) && avgScoreProp.ValueKind == JsonValueKind.Number && avgScoreProp.TryGetDouble(out var avgScore))
        {
            meanScore = (avgScore / 10.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        int popularity = media.TryGetProperty("popularity", out var popProp) && popProp.ValueKind == JsonValueKind.Number && popProp.TryGetInt32(out var pop)
            ? pop
            : 0;

        string format = media.TryGetProperty("format", out var formatProp) && formatProp.ValueKind == JsonValueKind.String
            ? formatProp.GetString()?.ToUpperInvariant() ?? "TV"
            : "TV";

        string? status = media.TryGetProperty("status", out var stProp) && stProp.ValueKind == JsonValueKind.String
            ? stProp.GetString()
            : null;

        DateTime? startDate = null;
        if (media.TryGetProperty("startDate", out var dateObj) && dateObj.ValueKind == JsonValueKind.Object)
        {
            var y = dateObj.TryGetProperty("year", out var yr) && yr.ValueKind == JsonValueKind.Number && yr.TryGetInt32(out var yearVal) ? yearVal : 0;
            var m = dateObj.TryGetProperty("month", out var mo) && mo.ValueKind == JsonValueKind.Number && mo.TryGetInt32(out var moVal) ? moVal : 1;
            var d = dateObj.TryGetProperty("day", out var dy) && dy.ValueKind == JsonValueKind.Number && dy.TryGetInt32(out var dyVal) ? dyVal : 1;

            if (y > 1900)
            {
                try
                {
                    var clampedM = Math.Clamp(m, 1, 12);
                    var maxDays = DateTime.DaysInMonth(y, clampedM);
                    startDate = new DateTime(y, clampedM, Math.Clamp(d, 1, maxDays), 0, 0, 0, DateTimeKind.Utc);
                }
                catch { /* Ignore invalid date */ }
            }
        }

        string? statusDetailed = status?.ToUpperInvariant() switch
        {
            "RELEASING" => format is "MANGA" or "ONE_SHOT" or "NOVEL" ? "currently_publishing" : AppConstants.AiringStatus.CurrentlyAiring,
            "NOT_YET_RELEASED" => format is "MANGA" or "ONE_SHOT" or "NOVEL" ? "not_yet_published" : AppConstants.AiringStatus.NotYetAired,
            "FINISHED" => format is "MANGA" or "ONE_SHOT" or "NOVEL" ? "finished" : AppConstants.AiringStatus.FinishedAiring,
            "CANCELLED" => "discontinued",
            "HIATUS" => "on_hiatus",
            _ => status?.ToLowerInvariant()
        };

        var item = new AnimeEntity
        {
            Id = primaryId,
            Title = title,
            EnglishTitle = english,
            JapaneseTitle = native,
            MainPictureUrl = coverUrl,
            Synopsis = synopsis,
            TotalEpisodes = totalEpisodes,
            Chapters = chapters,
            Volumes = volumes,
            MeanScore = meanScore,
            Popularity = popularity,
            AiringDate = startDate,
            StatusDetailed = statusDetailed,
            Type = format
        };

        if (media.TryGetProperty("countryOfOrigin", out var countryProp) && countryProp.ValueKind == JsonValueKind.String)
        {
            var country = countryProp.GetString();
            if (!string.IsNullOrWhiteSpace(country))
            {
                item.CountryOfOrigin = country;
            }
        }

        var altTitles = new List<string>();
        if (!string.IsNullOrWhiteSpace(romaji) && !altTitles.Contains(romaji, StringComparer.OrdinalIgnoreCase))
            altTitles.Add(romaji);
        if (!string.IsNullOrWhiteSpace(english) && !altTitles.Contains(english, StringComparer.OrdinalIgnoreCase))
            altTitles.Add(english);
        if (!string.IsNullOrWhiteSpace(native) && !altTitles.Contains(native, StringComparer.OrdinalIgnoreCase))
            altTitles.Add(native);
        if (media.TryGetProperty("synonyms", out var synsProp) && synsProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var syn in synsProp.EnumerateArray())
            {
                var s = syn.GetString();
                if (!string.IsNullOrWhiteSpace(s) && !altTitles.Contains(s, StringComparer.OrdinalIgnoreCase))
                    altTitles.Add(s);
            }
        }
        item.AlternativeTitles = altTitles;

        if (format is "MANGA" or "ONE_SHOT")
        {
            item.MediaKind = MediaKind.Manga;
        }
        else if (format is "NOVEL")
        {
            item.MediaKind = MediaKind.LightNovel;
        }
        else
        {
            item.MediaKind = MediaKind.Anime;
        }

        if (media.TryGetProperty("genres", out var genresProp) && genresProp.ValueKind == JsonValueKind.Array)
        {
            var genres = new List<string>();
            foreach (var g in genresProp.EnumerateArray())
            {
                var val = g.GetString();
                if (!string.IsNullOrEmpty(val)) genres.Add(val);
            }
            item.Genres = genres;
        }

        if (media.TryGetProperty("studios", out var studiosProp) && studiosProp.ValueKind == JsonValueKind.Object)
        {
            if (studiosProp.TryGetProperty("nodes", out var nodesProp) && nodesProp.ValueKind == JsonValueKind.Array)
            {
                var studios = new List<string>();
                var allStudios = new List<string>();
                foreach (var node in nodesProp.EnumerateArray())
                {
                    var name = node.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    var isAnimation = node.TryGetProperty("isAnimationStudio", out var isAnim) && isAnim.ValueKind == JsonValueKind.True;
                    if (isAnimation)
                    {
                        studios.Add(name);
                    }
                    allStudios.Add(name);
                }
                item.Studios = studios.Count > 0 ? studios : allStudios;
            }
        }

        return item;
    }

    public static void MapEntryToUserStatus(JsonElement entry, AnimeEntity item)
    {
        if (entry.TryGetProperty("status", out var stProp) && stProp.ValueKind == JsonValueKind.String)
        {
            item.Status = StatusMapper.FromAniList(stProp.GetString());
        }

        if (entry.TryGetProperty("progress", out var prProp) && prProp.ValueKind == JsonValueKind.Number && prProp.TryGetInt32(out var pr))
        {
            item.Progress = pr;
            item.ChaptersRead = pr;
        }

        if (entry.TryGetProperty("progressVolumes", out var pvProp) && pvProp.ValueKind == JsonValueKind.Number && pvProp.TryGetInt32(out var pv))
        {
            item.VolumesRead = pv;
        }

        if (entry.TryGetProperty("score", out var scProp) && scProp.ValueKind == JsonValueKind.Number && scProp.TryGetDouble(out var sc))
        {
            int score = (int)Math.Round(sc);
            item.Score = score == 0 ? "-" : score.ToString();
        }

        if (entry.TryGetProperty("repeat", out var repProp) && repProp.ValueKind == JsonValueKind.Number && repProp.TryGetInt32(out var rep))
        {
            item.RewatchCount = rep;
            item.IsRewatching = rep > 0 && item.Status == UserAnimeStatus.Watching;
        }

        if (entry.TryGetProperty("notes", out var notesProp) && notesProp.ValueKind == JsonValueKind.String)
        {
            item.Notes = notesProp.GetString();
        }

        if (entry.TryGetProperty("completedAt", out var date) && date.ValueKind == JsonValueKind.Object &&
            GetDatePart(date, "year") is > 1900 and <= 9999 and int year &&
            GetDatePart(date, "month") is >= 1 and <= 12 and int month &&
            GetDatePart(date, "day") is int day && day >= 1 && day <= DateTime.DaysInMonth(year, month))
        {
            item.DateCompleted = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);
        }
    }

    private static int? GetDatePart(JsonElement date, string part) =>
        date.TryGetProperty(part, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;
}
