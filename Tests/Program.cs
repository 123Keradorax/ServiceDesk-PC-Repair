using ServiceDeskWpf;
using Old = Before.CsvStore;
using static ServiceDeskWpf.CsvStore;
string FileName(string name) => Path.Combine(AppContext.BaseDirectory, "Data", name+".csv");
ReadResult Load(string name) => Read(FileName(name));
int count = 0;
void Check(bool ok,string message)
{
    if (!ok) throw new Exception(message);
    Console.WriteLine($"{++count:00} OK  {message}");
}
bool Throws<T>(Action action) where T:Exception
{
    try { action(); return false; } catch (T) { return true; }
}
var day = new DateTime(2026,10,1);
var tmp = Path.GetTempFileName();
try
{
    Check(Throws<IndexOutOfRangeException>(()=>Old.Read(FileName("variant-02"))),"D1 / Draft: IndexOutOfRangeException, Id 203");
    var old = Old.Read(FileName("valid"));
    Old.Write(tmp,old);
    Check(Throws<FormatException>(()=>Old.Read(tmp)),"D2 / Draft: FormatException, "+File.ReadLines(tmp).First());
    Check(Old.CountOverdue(old,day)==2,"D3 / Draft: 2 вместо 1");
    var records = Load("variant-02");
    Check(records.Tickets.Select(t=>t.Id).SequenceEqual([201,202]) && records.Warnings.Single().StartsWith("Строка 4:"),"D1 / Work: 201, 202 • "+records.Warnings.Single());
    var valid = Load("valid");
    Check(valid.Tickets.SequenceEqual(records.Tickets) && valid.Warnings.Count==0,"valid: 2 записи, 0 предупреждений");
    Write(tmp,valid.Tickets);
    Check(Read(tmp).Tickets.SequenceEqual(valid.Tickets) && File.ReadLines(tmp).SequenceEqual(File.ReadLines(FileName("valid"))),"D2 / Work: совпали все поля и строки");
    Check(CountOverdue(valid.Tickets,day)==1,"D3 / Work: 1, закрытая исключена");
    Check(CountOverdue(Load("today").Tickets,day)==1 && Load("today").Tickets.Count==2,"today: просрочена только 201");
    foreach(var n in new[]{"id","date","item","owner","status","separator"})
    {
        var r = Load(n);
        Check(r.Tickets.Single().Id==201 && r.Warnings.Single().StartsWith("Строка 3:"),n+" • "+r.Warnings.Single());
    }
    foreach (var n in new[]{"empty","wrong"})
        Check(Throws<InvalidDataException>(()=>Load(n)),n+" • InvalidDataException");
    Check(Throws<FileNotFoundException>(()=>Load("missing")),"missing • FileNotFoundException");
    Check(Load("header").Tickets.Count==0,"header: 0 записей");
    var all=Load("variant-check-02").Tickets;
    var copy=all.ToArray();
    var view=OperatorView.Select(all,day);
    Check(view.Select(t=>t.Id).SequenceEqual([201,203,204]),"Мастер А: 201, 203, 204");
    Write(tmp,all);
    Check(all.Count==6 && all.SequenceEqual(copy) && Read(tmp).Tickets.SequenceEqual(copy),"Сохранены 6 записей по 5 полей в исходном порядке");
    Check(OperatorView.Select([view[0] with {Id=209},view[0],view[0] with {Status="Завершена"}],day).Select(t=>t.Id).SequenceEqual([201,209]),"Одинаковый срок: сортировка по Id, завершённая исключена");
    Check(Throws<InvalidDataException>(()=>Write(tmp,[view[0] with {Item="ПК;1"}])),"Экспорт поля с разделителем отклонён");
}
finally { File.Delete(tmp); }
