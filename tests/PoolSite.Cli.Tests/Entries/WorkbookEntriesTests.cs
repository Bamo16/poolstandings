using ClosedXML.Excel;
using PoolSite.Cli.Entries;
using PoolSite.Core.Slates;

namespace PoolSite.Cli.Tests.Entries;

public sealed class WorkbookEntriesTests : IDisposable
{
    private static readonly WorkbookLayout Layout = new("Picks", "C", "Z", 4, 8);
    private static readonly SlateFile Bowls = SlateFile.Read(
        Path.Combine(AppContext.BaseDirectory, "slates", "2026-27-bowls"),
        "2026-27 bowls"
    );
    private static readonly Dictionary<string, string> WorkbookNames =
        Bowls.WorkbookNames.ToDictionary(name => name.Value, name => name.Key);

    private readonly XLWorkbook _workbook = new();
    private readonly IXLWorksheet _sheet;

    public WorkbookEntriesTests() => _sheet = _workbook.AddWorksheet(Layout.Sheet);

    public void Dispose() => _workbook.Dispose();

    [Fact]
    public void Entries_are_read_from_wherever_a_name_heads_a_column()
    {
        Write("C", "Ada", FirstSides());
        Write("H", " Milo ", FirstSides());
        _sheet.Cell("M4").Value = 0; // an unused block

        var entries = Read();

        Assert.Empty(entries.Problems);
        Assert.Equal(["ada", "milo"], entries.Entries.Select(entry => entry.Slug));
        Assert.Equal("Milo", entries.Entries[1].Name);
        Assert.Equal(FirstSides(), entries.Entries[1].Picks);
    }

    [Fact]
    public void A_pick_may_sit_one_column_over_beside_a_space()
    {
        Write("C", "Ada", FirstSides());
        _sheet.Cell("C10").Value = " ";
        _sheet.Cell("D10").Value = "Jack St";

        var entries = Read();

        Assert.Empty(entries.Problems);
        Assert.Equal("jacksonville-state", Assert.Single(entries.Entries).Picks[3]);
    }

    [Fact]
    public void A_name_nobody_knows_a_team_in_the_wrong_game_and_a_missing_pick_are_reported()
    {
        Write("C", "Ada", FirstSides());
        _sheet.Cell("C8").Value = "Bamma";
        _sheet.Cell("C9").Value = "Bama";
        _sheet.Cell("C10").Clear();

        Assert.Equal(
            [
                "Ada, game 1: 'Bamma' is no team",
                "Ada, game 2: Bama cannot play in it",
                "Ada, game 3: '' is no team",
            ],
            Read().Problems
        );
    }

    [Fact]
    public void A_later_playoff_pick_has_to_have_won_the_games_before_it()
    {
        var picks = FirstSides();
        picks[29] = "texas-tech"; // but Miami was picked to beat them in game 28
        Write("C", "Ada", picks);

        Assert.Equal(["Ada, game 29: Tech was not picked to win game 28"], Read().Problems.Take(1));
    }

    [Fact]
    public void Two_entries_with_one_name_are_refused()
    {
        Write("C", "Ada", FirstSides());
        Write("H", "ada", FirstSides());

        Assert.Equal(["ada: two entries have this name; add an initial"], Read().Problems);
    }

    [Fact]
    public void An_entry_can_be_renamed_and_a_rename_of_nobody_is_reported()
    {
        Write("C", "Ada", FirstSides());
        Write("H", "Milo", FirstSides());
        var layout = Layout with
        {
            Renames = new Dictionary<string, string> { ["Ada"] = "Adele", ["Zed"] = "Zoe" },
        };

        var entries = WorkbookEntries.Read(_sheet, layout, Bowls);

        Assert.Equal(["adele", "milo"], entries.Entries.Select(entry => entry.Slug));
        Assert.Equal("Adele", entries.Entries[0].Name);
        Assert.Equal(["Zed: no entry to rename"], entries.Problems);
    }

    [Fact]
    public void The_demo_file_holds_12_complete_entries()
    {
        var demo = CsvEntries.Read(
            Path.Combine(AppContext.BaseDirectory, "demo", "entries.csv"),
            Bowls.Slate
        );

        Assert.Empty(demo.Problems);
        Assert.Equal(12, demo.Entries.Count);
        Assert.All(demo.Entries, entry => Assert.Equal(35, entry.Picks.Count));
    }

    private EntryChecker Read() => WorkbookEntries.Read(_sheet, Layout, Bowls);

    private void Write(string column, string name, Dictionary<int, string> picks)
    {
        _sheet.Cell($"{column}{Layout.NameRow}").Value = name;
        foreach (var (number, teamId) in picks)
        {
            _sheet.Cell($"{column}{Layout.FirstPickRow + number - 1}").Value = WorkbookNames[
                teamId
            ];
        }
    }

    private static Dictionary<int, string> FirstSides()
    {
        Dictionary<int, string> picks = [];
        foreach (var game in Bowls.Slate.Games)
        {
            picks[game.Number] = game.SideA is Side.WinnerOf(var earlier)
                ? picks[earlier]
                : game.SideA.ToString();
        }

        return picks;
    }
}
