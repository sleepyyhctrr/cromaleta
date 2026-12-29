using System.IO.Enumeration;

namespace Studio.Core;

public enum RingScale { Days, Weeks, Months, Years }

public readonly record struct PeriodActivity(DateTimeOffset Start, DateTimeOffset End, int Files, long Bytes);

/// <summary>
/// Read-only summary of a folder's last-write activity across time.
/// NOTE: File timestamps reflect only the last modification time (LastWriteTimeUtc),
/// not a complete creation or editing history.
/// </summary>
public sealed record FolderStory(
    long Bytes,
    int Files,
    DateTimeOffset? First,
    DateTimeOffset? Last,
    RingScale Scale,
    IReadOnlyList<PeriodActivity> Periods,
    bool Complete,
    int IgnoredDates)
{
    public const int DefaultFileLimit = 20_000;
    private const int MinRings = 3;
    private const int MaxRings = 24;

    // Matches Engine.SkipInside so generated tool output and hidden metadata stay out of the story.
    private static readonly HashSet<string> GeneratedDirs = new(StringComparer.OrdinalIgnoreCase)
    {
        "node_modules", "bower_components", "__pycache__"
    };

    private static readonly DateTimeOffset UnixEpochFloor = new(1970, 1, 2, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FatEpochStart = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FatEpochEnd = new(1980, 1, 3, 0, 0, 0, TimeSpan.Zero);

    private static readonly EnumerationOptions SafeEnum = new()
    {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline,
        // A folder that cannot be read must be told, not taken for an empty one.
        IgnoreInaccessible = false,
        RecurseSubdirectories = false
    };

    /// <summary>Reads folder metadata using UtcNow as the reference date.</summary>
    public static FolderStory Read(string folder, CancellationToken token)
        => Read(folder, DateTimeOffset.UtcNow, token, DefaultFileLimit);

    /// <summary>
    /// Scans names, sizes, and last-write timestamps without opening file contents
    /// or following reparse points (links/junctions). Stops at <paramref name="maxFiles"/>
    /// and sets <see cref="Complete"/> to false when truncated or when directories cannot be read.
    /// </summary>
    public static FolderStory Read(string folder, DateTimeOffset now, CancellationToken token = default, int maxFiles = DefaultFileLimit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (maxFiles < 1) throw new ArgumentOutOfRangeException(nameof(maxFiles));

        var full = Path.GetFullPath(folder);
        if (!Directory.Exists(full)) throw new DirectoryNotFoundException(full);

        var rootAttr = File.GetAttributes(full);
        if ((rootAttr & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
            throw new IOException("Link, junction or offline placeholder");

        var utcNow = now.ToUniversalTime();
        var timestamps = new List<(DateTimeOffset Time, long Bytes)>();
        long totalBytes = 0;
        int totalFiles = 0;
        int ignoredDates = 0;
        bool complete = true, limited = false;

        var queue = new Queue<string>();
        queue.Enqueue(full);

        while (queue.Count > 0 && !limited)
        {
            token.ThrowIfCancellationRequested();
            var dir = queue.Dequeue();

            try
            {
                var entries = new FileSystemEnumerable<Entry>(dir, static (ref FileSystemEntry e) =>
                    new Entry(e.FileName.ToString(), e.IsDirectory, e.Attributes, e.Length, e.LastWriteTimeUtc), SafeEnum);

                foreach (var entry in entries)
                {
                    token.ThrowIfCancellationRequested();
                    if ((entry.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline)) != 0)
                        continue;

                    if (entry.IsDirectory)
                    {
                        if (SkipDirectory(dir, entry.Name, entry.Attributes)) continue;
                        queue.Enqueue(Path.Combine(dir, entry.Name));
                        continue;
                    }

                    if (IsOwnFile(entry.Name)) continue;

                    if (totalFiles >= maxFiles)
                    {
                        complete = false;
                        limited = true;
                        break;
                    }

                    totalFiles++;
                    totalBytes += Math.Max(0, entry.Length);

                    var written = entry.LastWriteUtc;
                    if (IsValidDate(written, utcNow))
                        timestamps.Add((written, Math.Max(0, entry.Length)));
                    else
                        ignoredDates++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // One folder that cannot be read does not hide the others.
                complete = false;
            }
        }

        if (timestamps.Count == 0)
            return new(totalBytes, totalFiles, null, null, RingScale.Days, [], complete, ignoredDates);

        DateTimeOffset first = timestamps[0].Time;
        DateTimeOffset last = timestamps[0].Time;
        for (int i = 1; i < timestamps.Count; i++)
        {
            var t = timestamps[i].Time;
            if (t < first) first = t;
            if (t > last) last = t;
        }

        var (scale, periods) = Bucketize(timestamps, first, utcNow);
        return new(totalBytes, totalFiles, first, last, scale, periods, complete, ignoredDates);
    }

    private readonly record struct Entry(string Name, bool IsDirectory, FileAttributes Attributes, long Length, DateTimeOffset LastWriteUtc);

    private static bool SkipDirectory(string parent, string name, FileAttributes attributes)
    {
        if (name.StartsWith('.') || GeneratedDirs.Contains(name)) return true;
        if ((attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) return true;
        try { return File.Exists(Path.Combine(parent, name, "pyvenv.cfg")); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static bool IsOwnFile(string name)
        => name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)
           || (name.StartsWith("cm-", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".ico", StringComparison.OrdinalIgnoreCase));

    private static bool IsValidDate(DateTimeOffset date, DateTimeOffset now)
    {
        if (date > now) return false;
        // Excludes 1601 FILETIME epoch, 1970-01-01 Unix epoch, and 1980-01-01/02 FAT/DOS epoch artifacts.
        if (date < UnixEpochFloor) return false;
        if (date >= FatEpochStart && date < FatEpochEnd) return false;
        return true;
    }

    private static (RingScale Scale, PeriodActivity[] Periods) Bucketize(
        List<(DateTimeOffset Time, long Bytes)> items,
        DateTimeOffset first,
        DateTimeOffset now)
    {
        var firstDay = new DateTimeOffset(first.UtcDateTime.Date, TimeSpan.Zero);
        var nowDay = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);

        int dayCount = (nowDay - firstDay).Days + 1;
        if (dayCount <= MaxRings)
        {
            int count = Math.Max(MinRings, dayCount);
            var origin = nowDay.AddDays(-(count - 1));
            return (RingScale.Days, FillFixed(items, origin, count, TimeSpan.FromDays(1)));
        }

        var firstWeek = StartOfWeek(firstDay);
        var nowWeek = StartOfWeek(nowDay);
        int weekCount = (nowWeek - firstWeek).Days / 7 + 1;
        if (weekCount <= MaxRings)
        {
            int count = Math.Max(MinRings, weekCount);
            var origin = nowWeek.AddDays(-7 * (count - 1));
            return (RingScale.Weeks, FillFixed(items, origin, count, TimeSpan.FromDays(7)));
        }

        var firstMonth = new DateTimeOffset(firstDay.Year, firstDay.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var nowMonth = new DateTimeOffset(nowDay.Year, nowDay.Month, 1, 0, 0, 0, TimeSpan.Zero);
        int monthCount = (nowMonth.Year - firstMonth.Year) * 12 + (nowMonth.Month - firstMonth.Month) + 1;
        if (monthCount <= MaxRings)
        {
            int count = Math.Max(MinRings, monthCount);
            var origin = nowMonth.AddMonths(-(count - 1));
            return (RingScale.Months, FillMonths(items, origin, count));
        }

        int yearSpan = nowDay.Year - firstDay.Year + 1;
        if (yearSpan <= MaxRings)
        {
            int count = Math.Max(MinRings, yearSpan);
            var originYear = nowDay.Year - (count - 1);
            return (RingScale.Years, FillYears(items, originYear, count, 1));
        }

        int yearsPerRing = (int)Math.Ceiling(yearSpan / (double)MaxRings);
        int groupedCount = (int)Math.Ceiling(yearSpan / (double)yearsPerRing);
        int startYear = nowDay.Year - groupedCount * yearsPerRing + 1;
        return (RingScale.Years, FillYears(items, startYear, groupedCount, yearsPerRing));
    }

    private static DateTimeOffset StartOfWeek(DateTimeOffset day)
    {
        int diff = ((int)day.DayOfWeek + 6) % 7; // Monday start
        return day.AddDays(-diff);
    }

    private static PeriodActivity[] FillFixed(List<(DateTimeOffset Time, long Bytes)> items, DateTimeOffset origin, int count, TimeSpan step)
    {
        var files = new int[count];
        var bytes = new long[count];
        double stepTicks = step.Ticks;

        foreach (var (t, b) in items)
        {
            int idx = (int)Math.Floor((t - origin).Ticks / stepTicks);
            idx = Math.Clamp(idx, 0, count - 1);
            files[idx]++;
            bytes[idx] += b;
        }

        var result = new PeriodActivity[count];
        for (int i = 0; i < count; i++)
        {
            var start = origin.AddTicks(step.Ticks * i);
            result[i] = new(start, start + step, files[i], bytes[i]);
        }
        return result;
    }

    private static PeriodActivity[] FillMonths(List<(DateTimeOffset Time, long Bytes)> items, DateTimeOffset origin, int count)
    {
        var files = new int[count];
        var bytes = new long[count];

        foreach (var (t, b) in items)
        {
            var u = t.UtcDateTime;
            int idx = (u.Year - origin.Year) * 12 + (u.Month - origin.Month);
            idx = Math.Clamp(idx, 0, count - 1);
            files[idx]++;
            bytes[idx] += b;
        }

        var result = new PeriodActivity[count];
        for (int i = 0; i < count; i++)
        {
            var start = origin.AddMonths(i);
            result[i] = new(start, start.AddMonths(1), files[i], bytes[i]);
        }
        return result;
    }

    private static PeriodActivity[] FillYears(List<(DateTimeOffset Time, long Bytes)> items, int originYear, int count, int yearsPerRing)
    {
        var files = new int[count];
        var bytes = new long[count];

        foreach (var (t, b) in items)
        {
            int idx = (t.UtcDateTime.Year - originYear) / yearsPerRing;
            idx = Math.Clamp(idx, 0, count - 1);
            files[idx]++;
            bytes[idx] += b;
        }

        var result = new PeriodActivity[count];
        for (int i = 0; i < count; i++)
        {
            int y = originYear + i * yearsPerRing;
            var start = new DateTimeOffset(y, 1, 1, 0, 0, 0, TimeSpan.Zero);
            result[i] = new(start, new DateTimeOffset(y + yearsPerRing, 1, 1, 0, 0, 0, TimeSpan.Zero), files[i], bytes[i]);
        }
        return result;
    }
}
