using System.CommandLine;
using IPhoneImporter.Commands;
using IPhoneImporter.Infrastructure;
using IPhoneImporter.Services;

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

var rootCommand = new RootCommand("Import photos and videos from a connected iPhone")
{
    outputOption,
    dryRunOption,
    resetOption,
    verboseOption,
    debugOption
};

rootCommand.SetHandler(async (output, dryRun, reset, verbose, debug) =>
{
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
    Environment.Exit(await importCmd.ExecuteAsync(output.FullName, dryRun, verbose, debug));

}, outputOption, dryRunOption, resetOption, verboseOption, debugOption);

return await rootCommand.InvokeAsync(args);
