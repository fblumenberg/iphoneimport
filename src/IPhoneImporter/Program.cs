using System.CommandLine;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using IPhoneImporter.Commands;
using IPhoneImporter.Forms;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using IPhoneImporter.Services;

// Suppress console window in GUI mode (OutputType stays Exe)
[DllImport("kernel32.dll")] static extern bool FreeConsole();

if (args.Length == 0)
{
    FreeConsole();
    var thread = new Thread(() =>
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new ImportForm());
    });
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    return 0;
}

// --- existing CLI code unchanged from this point ---

var outputOption = new Option<DirectoryInfo?>(
    aliases: ["--output", "-o"],
    description: "Output folder for imported files");

var dryRunOption = new Option<bool>(
    name: "--dry-run",
    description: "List files that would be imported without copying them",
    getDefaultValue: () => false);

var resetOption = new Option<bool>(
    name: "--reset",
    description: "Clear import history (next run will re-import all files)",
    getDefaultValue: () => false);

var verboseOption = new Option<bool>(
    aliases: ["--verbose", "-v"],
    description: "Print each file's device path during scan and source→destination path during import",
    getDefaultValue: () => false);

var debugOption = new Option<bool>(
    name: "--debug",
    description: "Print service-level diagnostics (root probing, directory walk, raw filepaths). Implies --verbose.",
    getDefaultValue: () => false);

var fromOption = new Option<string?>("--from",
    "Earliest month to include (yyyyMM, inclusive). Directories with an earlier month prefix are skipped.");
var toOption = new Option<string?>("--to",
    "Latest month to include (yyyyMM, inclusive). Directories with a later month prefix are skipped.");

var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
{
    outputOption,
    dryRunOption,
    resetOption,
    verboseOption,
    debugOption,
    fromOption,
    toOption
};

static bool IsValidYearMonth(string s) =>
    s.Length == 6 && s.All(char.IsDigit) && int.Parse(s[4..]) is >= 1 and <= 12;

rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug, from, to) =>
{
    if (from != null && !IsValidYearMonth(from))
    {
        Console.Error.WriteLine($"Error: --from '{from}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1); return;
    }
    if (to != null && !IsValidYearMonth(to))
    {
        Console.Error.WriteLine($"Error: --to '{to}' is not a valid yyyyMM value (e.g. 202606).");
        Environment.Exit(1); return;
    }
    if (from != null && to != null && string.CompareOrdinal(from, to) > 0)
    {
        Console.Error.WriteLine($"Error: --from ({from}) must not be later than --to ({to}).");
        Environment.Exit(1); return;
    }

    DateRangeFilter? filter = (from != null || to != null) ? new DateRangeFilter(from, to) : null;

    // Compose services
    var repo = new HistoryRepository();
    var historyService = new ImportHistoryService(repo);
    var deviceService = new DeviceService();
    var enumerator = new MediaFileEnumerator();
    var importer = new FileImporter(historyService);

    if (reset)
    {
        var cmd = new ResetCommand(repo);
        Environment.Exit(cmd.Execute());
        return;
    }

    if (output is null)
    {
        Console.Error.WriteLine("Error: --output is required for import.");
        Environment.Exit(1);
        return;
    }

    var importCmd = new ImportCommand(deviceService, enumerator, importer, historyService);
    Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug, filter));

}, outputOption, dryRunOption, resetOption, verboseOption, debugOption, fromOption, toOption);

return await rootCommand.InvokeAsync(args);
