using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Kad2.Core.Data;
using Kad2.Core.Models;

namespace Kad2.Web.Services;

public sealed record DataManifest
{
    [JsonPropertyName("files")]
    public List<string> Files { get; init; } = new();
}

/// <summary>
/// wwwroot/data klasöründeki bölüm dosyalarını çalışma anında okur. Dosya listesi
/// manifest.json'dan gelir (tools/sync-data.ps1 üretir), böylece yeni dosya eklemek için
/// koda dokunmak gerekmez.
/// </summary>
public sealed class QuestionRepository(HttpClient http)
{
    private QuestionLibrary? _library;

    public string? LoadError { get; private set; }

    public async Task<QuestionLibrary> GetLibraryAsync()
    {
        if (_library is not null)
        {
            return _library;
        }

        try
        {
            var manifest = await http.GetFromJsonAsync<DataManifest>("data/manifest.json", StorageJson.Options);
            var names = manifest?.Files ?? new List<string>();

            var files = new List<DataFile>(names.Count);
            foreach (var name in names)
            {
                if (string.IsNullOrWhiteSpace(name) || name.Contains("..", StringComparison.Ordinal))
                {
                    continue;
                }

                try
                {
                    var json = await http.GetStringAsync($"data/{name}");
                    files.Add(new DataFile(name, json));
                }
                catch (HttpRequestException)
                {
                    // Manifest'te olup klasörde olmayan dosya: sessizce atlanır.
                }
            }

            _library = QuestionLibraryBuilder.Build(files);
            LoadError = _library.TotalQuestionCount == 0
                ? "Soru bulunamadı. data klasörüne bölüm dosyalarını koyup tools/sync-data.ps1 çalıştır."
                : null;
        }
        catch (Exception ex)
        {
            LoadError = $"Veri okunamadı: {ex.Message}";
            _library = QuestionLibrary.Empty;
        }

        return _library;
    }
}
