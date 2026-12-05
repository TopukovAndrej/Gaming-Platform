using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Renamed to BonusFixed to avoid naming collisions
/// </summary>
public class BonusFixed
{
    public string Id { get; set; }

    public decimal Amount { get; set; }

    public bool IsActive { get; set; }
}

/// <summary>
/// Renamed to BonusServiceFixed to avoid naming collisions
/// </summary>
public class BonusServiceFixed
{
    private readonly HttpClient _httpClient;

    private readonly string _bonusApiUrl;

    public BonusServiceFixed(HttpClient httpClient, string bonusApiUrl)
    {
        _httpClient = httpClient;

        // #1
        _bonusApiUrl = bonusApiUrl;
    }

    public async Task<List<Bonus>> GetActiveBonuses(string playerId)
    {
        // #2
        var response = await _httpClient.GetAsync(_bonusApiUrl + "/api/bonuses/active/" + playerId);

        if (!response.IsSuccessStatusCode)
        {
            // #3
            throw new Exception("Request failed: " + await response.Content.ReadAsStringAsync());
        }

        var json = await response.Content.ReadAsStringAsync();

        var bonuses = JsonSerializer.Deserialize<List<Bonus>>(json);

        return bonuses;
    }
}