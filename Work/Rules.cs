using System.Globalization;
using System.IO;
using System.Text;
namespace ServiceDeskWpf;

internal record Ticket(int Id, string Item, string Owner, DateTime Due, string Status);
internal record ReadResult(List<Ticket> Tickets, List<string> Warnings);

internal static class CsvStore
{
    const string Header = "Id;Item;Owner;Due;Status";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static ReadResult Read(string path)
    {
        var lines = File.ReadAllLines(path, new UTF8Encoding(false, true));
        if (lines.FirstOrDefault() != Header)
            throw new InvalidDataException($"Ожидается заголовок {Header}");
        var result = new ReadResult([], []);
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            var c = lines[i].Split(';');
            string error;
            if (c.Length != 5) error = "ожидается пять полей";
            else if (!int.TryParse(c[0], NumberStyles.Integer, Inv, out int id)) error = "неверный Id";
            else if (string.IsNullOrWhiteSpace(c[1]) || string.IsNullOrWhiteSpace(c[2])) error = "не задан компьютер или мастер";
            else if (!DateTime.TryParseExact(c[3], "dd.MM.yyyy", Inv, DateTimeStyles.None, out var date)) error = "неверная дата";
            else if (c[4] is not ("Открыта" or "Завершена")) error = "неизвестный статус";
            else
            {
                result.Tickets.Add(new(id, c[1], c[2], date, c[4]));
                continue;
            }
            result.Warnings.Add($"Строка {i + 1}: {error}");
        }
        return result;
    }

    public static void Write(string path, IEnumerable<Ticket> rows)
    {
        var lines = new List<string> { Header };
        foreach (var t in rows)
        {
            if (t.Item.IndexOfAny([';', '\r', '\n']) >= 0 || t.Owner.IndexOfAny([';', '\r', '\n']) >= 0)
                throw new InvalidDataException("В поле обнаружен разделитель или перенос строки");
            lines.Add(FormattableString.Invariant($"{t.Id};{t.Item};{t.Owner};{t.Due:dd.MM.yyyy};{t.Status}"));
        }
        File.WriteAllLines(path, lines, Encoding.UTF8);
    }

    public static int CountOverdue(IEnumerable<Ticket> rows, DateTime today) =>
        rows.Count(t => t.Status == "Открыта" && t.Due.Date < today.Date);
}

internal static class OperatorView
{
    // У очереди мастера нет ограничения по дате.
    public static List<Ticket> Select(IEnumerable<Ticket> rows, DateTime today) =>
        rows.Where(t => t.Status == "Открыта" && t.Owner == "Мастер А")
            .OrderBy(t => t.Due).ThenBy(t => t.Id).ToList();
}
