namespace PoolSite.Core;

/// <summary>Reads the repo's small hand-kept CSV files: a header row, and no quoted fields.</summary>
public static class CsvFile
{
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Read(string path)
    {
        var lines = File.ReadAllLines(path)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(','))
            .ToList();
        if (lines is not [var header, .. var rows])
            throw new InvalidDataException($"{path} is empty");

        if (rows.Find(row => row.Length != header.Length) is { } odd)
        {
            throw new InvalidDataException(
                $"{path}: expected {header.Length} fields, got {odd.Length}: {string.Join(',', odd)}"
            );
        }

        return
        [
            .. rows.Select(row =>
                header.Zip(row).ToDictionary(pair => pair.First, pair => pair.Second)
            ),
        ];
    }
}
