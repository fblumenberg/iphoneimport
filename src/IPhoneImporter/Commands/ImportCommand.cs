using IPhoneImporter.Exceptions;
using IPhoneImporter.Models;
using IPhoneImporter.Services;
using Spectre.Console;

namespace IPhoneImporter.Commands;

public sealed class ImportCommand
{
    private readonly IDeviceService _deviceService;
    private readonly IMediaFileEnumerator _enumerator;
    private readonly IFileImporter _importer;
    private readonly IImportHistoryService _history;

    public ImportCommand(
        IDeviceService deviceService,
        IMediaFileEnumerator enumerator,
        IFileImporter importer,
        IImportHistoryService history)
    {
        _deviceService = deviceService;
        _enumerator = enumerator;
        _importer = importer;
        _history = history;
    }

    public async Task<int> ExecuteAsync(string outputFolder, bool dryRun,
        bool verbose = false, bool debug = false, DateRangeFilter? filter = null)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        if (dryRun)
            AnsiConsole.MarkupLine("[cyan]DRY RUN:[/] No files will be copied.");

        AnsiConsole.MarkupLine("[grey]Scanning iPhone...[/]");

        if (debug) verbose = true;

        Action<string>? debugCallback = debug
            ? msg => AnsiConsole.MarkupLine($"[grey]{Markup.Escape(msg)}[/]")
            : null;

        // Step 1: Connect to device (fatal if fails)
        MediaDevices.MediaDevice? device = null;
        try
        {
            device = _deviceService.Connect();
        }
        catch (DeviceNotFoundException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            return 1;
        }
        catch (DeviceAccessDeniedException ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] {ex.Message}");
            return 1;
        }

        using (device)
        {
            var adapter = new MediaDeviceAdapter(device);

            // Step 2: Enumerate files
            List<MediaFile> files;
            if (verbose)
            {
                files = [];
                foreach (var file in _enumerator.EnumerateFiles(adapter, onDebug: debugCallback, filter: filter))
                {
                    AnsiConsole.MarkupLine($"[grey]SCAN[/]  {Markup.Escape(file.DevicePath)}");
                    files.Add(file);
                }
            }
            else
            {
                files = _enumerator.EnumerateFiles(adapter, filter: filter).ToList();
            }
            int newCount = files.Count(f => !_history.IsAlreadyImported(f));
            int skipCount = files.Count - newCount;

            AnsiConsole.MarkupLine(
                $"Found [bold]{files.Count}[/] files ([green]{newCount} new[/], [grey]{skipCount} already imported[/])");

            if (newCount == 0)
            {
                AnsiConsole.MarkupLine("[grey]Nothing to import.[/]");
                return 0;
            }

            // Step 3: Ensure output folder exists (fatal if can't create)
            if (!dryRun)
            {
                try
                {
                    Directory.CreateDirectory(outputFolder);
                }
                catch (IOException ex)
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Cannot create output folder: {ex.Message}");
                    return 1;
                }
                catch (UnauthorizedAccessException ex)
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Cannot create output folder: {ex.Message}");
                    return 1;
                }
            }

            // Step 4: Import with progress bar or verbose per-file output
            Models.ImportResult result = null!;

            if (verbose)
            {
                result = await Task.Run(() =>
                    _importer.Import(
                        files,
                        outputFolder,
                        adapter,
                        dryRun,
                        onProgress: (file, cur, total) =>
                        {
                            var dest = Path.Combine(outputFolder, file.FileName);
                            var prefix = dryRun ? "[cyan]DRY RUN[/] " : string.Empty;
                            AnsiConsole.MarkupLine(
                                $"{prefix}[grey]{Markup.Escape(file.DevicePath)}[/] → [green]{Markup.Escape(dest)}[/]");
                        }));
            }
            else
            {
                await AnsiConsole.Progress()
                    .AutoClear(false)
                    .Columns(new TaskDescriptionColumn(), new ProgressBarColumn(), new PercentageColumn(), new SpinnerColumn())
                    .StartAsync(async ctx =>
                    {
                        var task = ctx.AddTask("[green]Importing[/]", maxValue: newCount);

                        result = await Task.Run(() =>
                            _importer.Import(
                                files,
                                outputFolder,
                                adapter,
                                dryRun,
                                onProgress: (file, cur, total) =>
                                {
                                    task.Increment(1);
                                }));
                    });
            }

            // Step 5: Print per-file warnings for failures
            foreach (var (fileName, reason) in result.Failures)
                AnsiConsole.MarkupLine($"[yellow]WARN:[/] Failed to import {fileName} — {reason}. Skipping.");

            // Step 6: Summary
            stopwatch.Stop();
            var elapsed = FormatElapsed(stopwatch.Elapsed);
            var action = dryRun ? "would copy" : "copied";
            AnsiConsole.MarkupLine(
                $"\nDone. [green]{result.Copied} {action}[/], " +
                $"[red]{result.Failed} failed[/], " +
                $"[grey]{result.Skipped} skipped[/]. " +
                $"Elapsed: {elapsed}");

            return result.Failed > 0 ? 2 : 0;
        }
    }

    private static string FormatElapsed(TimeSpan t) =>
        t.TotalMinutes >= 1
            ? $"{(int)t.TotalMinutes}m {t.Seconds}s"
            : $"{t.Seconds}s";
}
