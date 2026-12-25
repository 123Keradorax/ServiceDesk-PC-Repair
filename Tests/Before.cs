using System.Globalization;
using System.IO;
using System.Text;



namespace Before;

internal record Ticket(int Id, string Item, string Owner, DateTime Due, string Status);

internal static class TestData
{
    public static List<Ticket> Create(DateTime today) =>
    [
        new Ticket(101, "Компьютер А", "Мастер А", today.AddDays(-2), "Открыта"),
        new Ticket(102, "Компьютер Б", "Мастер Б", today.AddDays(-1), "Завершена")
    ];

    public static int CountOverdue(IEnumerable<Ticket> tickets, DateTime today) =>
        tickets.Count(t => t.Status != "Завершена" && t.Due.Date < today.Date);
}

internal static class CsvStore
{
    public static List<Ticket> Read(string path)
    {
        var rows = new List<Ticket>();
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8).Skip(1))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cells = line.Split(';');
            rows.Add(new Ticket(int.Parse(cells[0]), cells[1], cells[2],
                DateTime.ParseExact(cells[3], "dd.MM.yyyy", CultureInfo.InvariantCulture), cells[4]));
        }
        return rows;
    }

    public static void Write(string path, IEnumerable<Ticket> rows)
    {
        var lines = new List<string> { "Id,Item,Owner,Due,Status" };
        lines.AddRange(rows.Select(t => $"{t.Id},{t.Item},{t.Owner},{t.Due:yyyy-MM-dd},{t.Status}"));
        File.WriteAllLines(path, lines, Encoding.UTF8);
    }

    public static int CountOverdue(IEnumerable<Ticket> rows, DateTime today) =>
        rows.Count(t => t.Due.Date < today.Date);
}

