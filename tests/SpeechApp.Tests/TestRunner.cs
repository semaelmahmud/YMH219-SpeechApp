using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace SpeechApp.Tests;

/// <summary>[Test] ile işaretli metotlar test olarak çalıştırılır.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAttribute : Attribute { }

public static class Assert
{
    public static void True(bool kosul, string mesaj = "Koşul false")
    { if (!kosul) throw new Exception(mesaj); }

    public static void Equal<T>(T beklenen, T gercek, string? mesaj = null)
    {
        if (!EqualityComparer<T>.Default.Equals(beklenen, gercek))
            throw new Exception(mesaj ?? $"Beklenen <{beklenen}>, gelen <{gercek}>");
    }

    public static TEx Throws<TEx>(Action a) where TEx : Exception
    {
        try { a(); }
        catch (TEx ex) { return ex; }
        catch (Exception ex) { throw new Exception($"{typeof(TEx).Name} bekleniyordu, {ex.GetType().Name} geldi"); }
        throw new Exception($"{typeof(TEx).Name} bekleniyordu, hata oluşmadı");
    }
}

public static class TestRunner
{
    private static readonly List<string> Notlar = new();

    /// <summary>Test raporuna bilgi notu ekler (ör. hangi ses/tanıyıcı kullanıldı).</summary>
    public static void Bilgi(string not) { lock (Notlar) Notlar.Add(not); }

    /// <summary>Tüm test sınıflarını çalıştırır, sonucu konsola ve dosyaya yazar. Başarısızlık varsa 1 döner.</summary>
    public static int Calistir(string baslik)
    {
        var rapor = new StringBuilder();
        void Yaz(string s) { Console.WriteLine(s); rapor.AppendLine(s); }

        Yaz($"# {baslik}");
        Yaz($"Tarih: {DateTime.Now:yyyy-MM-dd HH:mm:ss}  |  .NET {Environment.Version}  |  {Environment.OSVersion}");
        Yaz("");
        int gecen = 0, kalan = 0;
        var testler = Assembly.GetExecutingAssembly().GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                .Select(m => (t, m)))
            .OrderBy(x => x.t.Name).ThenBy(x => x.m.MetadataToken);

        foreach (var (tip, metot) in testler)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var sonuc = metot.Invoke(null, null);
                if (sonuc is Task task) task.GetAwaiter().GetResult();
                gecen++;
                Yaz($"[GEÇTİ]  {tip.Name}.{metot.Name}  ({sw.ElapsedMilliseconds} ms)");
            }
            catch (Exception ex)
            {
                var ic = ex is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : ex;
                kalan++;
                Yaz($"[KALDI]  {tip.Name}.{metot.Name}  → {ic.GetType().Name}: {ic.Message}");
            }
        }
        Yaz("");
        Yaz($"Toplam: {gecen + kalan}, Geçen: {gecen}, Kalan: {kalan}");
        if (Notlar.Count > 0)
        {
            Yaz("");
            Yaz("Notlar:");
            foreach (var n in Notlar) Yaz("  - " + n);
        }

        var dosya = Path.Combine(CozumKlasoru() ?? AppContext.BaseDirectory, "test-results.txt");
        try { File.WriteAllText(dosya, rapor.ToString(), new UTF8Encoding(true)); Console.WriteLine($"Rapor: {dosya}"); }
        catch (Exception ex) { Console.WriteLine("Rapor yazılamadı: " + ex.Message); }
        return kalan == 0 ? 0 : 1;
    }

    private static string? CozumKlasoru()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !d.GetFiles("*.sln").Any()) d = d.Parent;
        return d?.FullName;
    }
}
