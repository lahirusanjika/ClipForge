namespace ClipForge.Core;

public enum Preset { BestSafe, Mp3, Turbo, Bulk }

public static class PresetArgs
{
    private const string ProgressTemplate =
        "--progress-template \"download:PROGRESS:%(progress._percent_str)s|DOWN:%(progress._downloaded_bytes)s|TOTAL:%(progress._total_bytes)s|EST:%(progress._total_bytes_estimate)s|SPEED:%(progress._speed_str)s\"";
    private const string Common = "--windows-filenames --trim-filenames 200 --newline --progress --no-mtime --no-color " + ProgressTemplate;
    private const string BestMergeFormat = "-f \"bv*[height<=720]+ba/best[height<=720]/best\" --merge-output-format mp4";
    private const string BestFallbackFormat = "-f \"best[height<=720]/best\"";
    private const string TurboFormat = "-f \"best[height<=720]/best\"";
    private const string Mp3Format = "-x --audio-format mp3 --audio-quality 0";
    private const string BestSpeed = "-N 8 --concurrent-fragments 8 --http-chunk-size 4M";
    private const string TurboSpeed = "-N 16 --concurrent-fragments 16 --http-chunk-size 8M";
    private const string BulkSpeed = "-N 8 --concurrent-fragments 8 --http-chunk-size 4M";

    public static string Build(Preset p, bool allowMerge, bool fastMode)
    {
        var playlistArg = p == Preset.Bulk ? "--yes-playlist" : "--no-playlist";
        if (p == Preset.Mp3)
        {
            return $"{Common} {playlistArg} {Mp3Format}".Trim();
        }

        var format = p == Preset.Turbo
            ? TurboFormat
            : (allowMerge ? BestMergeFormat : BestFallbackFormat);
        var speedArgs = fastMode
            ? $" {TurboSpeed}"
            : p switch
            {
                Preset.Turbo => $" {TurboSpeed}",
                Preset.Bulk => $" {BulkSpeed}",
                _ => $" {BestSpeed}"
            };
        return $"{Common} {playlistArg} {format}{speedArgs}".Trim();
    }
}
