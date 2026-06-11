using IPhoneImporter.Infrastructure;
using IPhoneImporter.Models;
using Spectre.Console;

namespace IPhoneImporter.Commands;

public sealed class ResetCommand
{
    private readonly IHistoryRepository _repo;

    public ResetCommand(IHistoryRepository repo) => _repo = repo;

    public int Execute()
    {
        _repo.Save(new ImportHistory());  // overwrite with empty history
        AnsiConsole.MarkupLine("[green]Import history cleared.[/] Next run will re-import all files.");
        return 0;
    }
}
