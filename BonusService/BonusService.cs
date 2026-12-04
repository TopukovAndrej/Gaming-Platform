using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

public class Bonus
{
    public string Id { get; set; }
    public decimal Amount { get; set; }
    public bool IsActive { get; set; }
}

public class BonusService
{
    private readonly HttpClient _httpClient;
    private readonly string _bonusApiUrl;

    public BonusService(HttpClient httpClient, string bonusApiUrl)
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