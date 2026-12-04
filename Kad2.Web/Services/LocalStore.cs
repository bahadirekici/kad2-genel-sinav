using System.Text.Json;
using Microsoft.JSInterop;

namespace Kad2.Web.Services;

/// <summary>localStorage'a JSON okuyup yazar. Bozuk kayıt uygulamayı çökertmez, atılır.</summary>
public sealed class LocalStore(IJSRuntime js)
{
    public async Task<T?> GetAsync<T>(string key)
    {
        string? raw;
        try
        {
            raw = await js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (JSException)
        {
            return default;
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(raw, StorageJson.Options);
        }
        catch (JsonException)
        {
            await RemoveAsync(key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value)
    {
        var json = JsonSerializer.Serialize(value, StorageJson.Options);
        await js.InvokeVoidAsync("localStorage.setItem", key, json);
    }

    public async Task RemoveAsync(string key)
        => await js.InvokeVoidAsync("localStorage.removeItem", key);
}
