using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using SimpleTools.Models;

namespace SimpleTools.Services;

/// <summary>Keeps the minigolf game in the browser's localStorage, so a reload loses nothing.</summary>
public sealed class GameStorage(IJSRuntime js)
{
    private const string MinigolfKey = "simple-tools.minigolf.v1";

    public async Task<MinigolfGame> LoadMinigolfAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", MinigolfKey);
            if (!string.IsNullOrEmpty(json)
                && JsonSerializer.Deserialize(json, GameJsonContext.Default.MinigolfGame) is { } game)
            {
                game.Normalize();
                return game;
            }
        }
        catch (Exception)
        {
            // Storage unavailable (e.g. blocked by the browser) or data unreadable: start fresh.
        }
        return new MinigolfGame();
    }

    /// <summary>Saves the game; returns false if the browser refused (e.g. private mode, storage full).</summary>
    public async Task<bool> SaveMinigolfAsync(MinigolfGame game)
    {
        try
        {
            var json = JsonSerializer.Serialize(game, GameJsonContext.Default.MinigolfGame);
            await js.InvokeVoidAsync("localStorage.setItem", MinigolfKey, json);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

[JsonSerializable(typeof(MinigolfGame))]
internal sealed partial class GameJsonContext : JsonSerializerContext;
