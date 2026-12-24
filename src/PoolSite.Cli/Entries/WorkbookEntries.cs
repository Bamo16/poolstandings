using ClosedXML.Excel;
using PoolSite.Core.Slates;

namespace PoolSite.Cli.Entries;

/// <summary>Reads entries from a commissioner's workbook: a name above each entrant's column of picks.</summary>
internal static class WorkbookEntries
{
    public static EntryChecker Read(string path, WorkbookLayout layout, SlateFile slate)
    {
        // Shared, because the commissioner's workbook may be open in Excel.
        using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite
        );
        using var workbook = new XLWorkbook(stream);

        return Read(workbook.Worksheet(layout.Sheet), layout, slate);
    }

    internal static EntryChecker Read(IXLWorksheet sheet, WorkbookLayout layout, SlateFile slate)
    {
        var checker = new EntryChecker(slate.Slate);
        var first = XLHelper.GetColumnNumberFromLetter(layout.FirstColumn);
        var last = XLHelper.GetColumnNumberFromLetter(layout.LastColumn);
        var unused = layout.Renames.Keys.ToHashSet();
        for (var column = first; column <= last; column++)
        {
            // Unused blocks hold a 0 or an error where the name goes.
            if (sheet.Cell(layout.NameRow, column).CachedValue is not { IsText: true } name)
                continue;

            if (string.IsNullOrWhiteSpace(name.GetText()))
                continue;

            var written = name.GetText().Trim();
            unused.Remove(written);
            checker.Add(layout.Renames.GetValueOrDefault(written, written), gameNumber =>
                Pick(gameNumber, column)
            );
        }

        foreach (var name in unused)
            checker.AddProblem($"{name}: no entry to rename");

        return checker;

        // A pick sits in the entrant's first column, or in the next where that holds only a space.
        (string?, string) Pick(int gameNumber, int column)
        {
            var row = layout.FirstPickRow + gameNumber - 1;
            var written = Text(row, column) is { Length: > 0 } text ? text : Text(row, column + 1);

            return (slate.WorkbookNames.GetValueOrDefault(written), written);
        }

        string Text(int row, int column) => sheet.Cell(row, column).CachedValue.ToString().Trim();
    }
}

/// <summary>Where a workbook keeps its entries: names in one row, and game 1's picks in another.</summary>
internal sealed record WorkbookLayout(
    string Sheet,
    string FirstColumn,
    string LastColumn,
    int NameRow,
    int FirstPickRow
)
{
    /// <summary>The name to show, by the name the workbook has.</summary>
    public IReadOnlyDictionary<string, string> Renames { get; init; } =
        new Dictionary<string, string>();
}
