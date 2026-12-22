using System.Globalization;
using PoolSite.Core;
using PoolSite.Core.Slates;

namespace PoolSite.Cli.Entries;

/// <summary>Reads entries from a CSV file: a name, then the id of the team picked in each numbered game.</summary>
internal static class CsvEntries
{
    public static EntryChecker Read(string path, Slate slate)
    {
        var checker = new EntryChecker(slate);
        foreach (var row in CsvFile.Read(path))
        {
            checker.Add(row["name"], gameNumber =>
            {
                var written = row[gameNumber.ToString(CultureInfo.InvariantCulture)];

                return (slate.Teams.FirstOrDefault(team => team.Id == written)?.Id, written);
            });
        }

        return checker;
    }
}
