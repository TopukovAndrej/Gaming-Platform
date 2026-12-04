using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Renamed Bonus to BonusFixed to avoid naming collisions.
/// Acts as a DTO for the bonus data
/// </summary>
public class BonusFixed
{
    public string Id { get; set; }
    public decimal Amount { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Renamed to BonusServiceFixed to avoid naming collisions.
/// </summary>
public class BonusServiceFixed
{
    private readonly HttpClient _httpClient;
    private readonly string _bonusApiUrl;

    public BonusServiceFixed(HttpClient httpClient, string bonusApiUrl)
    {
        _httpClient = httpClient;
    }

    public async Task<List<Bonus>> GetActiveBonuses(string playerId)
    {
        var response = _httpClient.GetAsync(_bonusApiUrl + "/api/bonuses/active/" +
        playerId).Result;

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception("Request failed: " +
            response.Content.ReadAsStringAsync().Result);
        }

        var json = await response.Content.ReadAsStringAsync();

        var bonuses = JsonSerializer.Deserialize<List<Bonus>>(json);

        return bonuses;
    }
}