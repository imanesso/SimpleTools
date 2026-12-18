using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.JSInterop;
using SimpleTools.Models;

namespace SimpleTools.Services;

/// <summary>Keeps the games in the browser's localStorage, so a reload loses nothing.</summary>
public sealed class GameStorage(IJSRuntime js)
{
    private const string MinigolfKey = "simple-tools.minigolf.v1";
    private const string PadelKey = "simple-tools.padel.v1";

    public Task<MinigolfGame> LoadMinigolfAsync() =>
        LoadAsync(MinigolfKey, GameJsonContext.Default.MinigolfGame, game => game.Normalize());

    public Task<bool> SaveMinigolfAsync(MinigolfGame game) =>
        SaveAsync(MinigolfKey, GameJsonContext.Default.MinigolfGame, game);

    public Task<PadelSession> LoadPadelAsync() =>
        LoadAsync(PadelKey, GameJsonContext.Default.PadelSession, session => session.Normalize());

    public Task<bool> SavePadelAsync(PadelSession session) =>
        SaveAsync(PadelKey, GameJsonContext.Default.PadelSession, session);

    private async Task<T> LoadAsync<T>(string key, JsonTypeInfo<T> type, Action<T> normalize) where T : class, new()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", key);
            if (!string.IsNullOrEmpty(json) && JsonSerializer.Deserialize(json, type) is { } game)
            {
                normalize(game);
                return game;
            }
        }
        catch (Exception)
        {
            // Storage unavailable (e.g. blocked by the browser) or data unreadable: start fresh.
        }
        return new T();
    }

    /// <summary>Returns false if the browser refused (e.g. private mode, storage full).</summary>
    private async Task<bool> SaveAsync<T>(string key, JsonTypeInfo<T> type, T game)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(game, type));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

[JsonSerializable(typeof(MinigolfGame))]
[JsonSerializable(typeof(PadelSession))]
internal sealed partial class GameJsonContext : JsonSerializerContext;
