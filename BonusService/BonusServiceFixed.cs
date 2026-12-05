using System.Net;
using System.Text.Json;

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
/// Custom exception class intended for the failures of the external API
/// </summary>
public class BonusException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public BonusException(HttpStatusCode statusCode, string message, Exception? innerException = null) : base(message, innerException)
    {
        StatusCode = statusCode;
    }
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

    // #14
    public async Task<List<BonusFixed>> GetActiveBonuses(string playerId, CancellationToken ct = default)
    {
        // #11
        if (string.IsNullOrWhiteSpace(playerId))
        {
            throw new ArgumentException("Invalid player ID");
        }

        string uri = _bonusApiUrl + "/api/bonuses/active/" + Uri.EscapeDataString(playerId);

        // #2, #14, #12
        using var response = await _httpClient.GetAsync(uri, ct);

        if (!response.IsSuccessStatusCode)
        {
            // #3, #4
            throw new BonusException(response.StatusCode, "Failed to retrieve active bonus data");
        }

        // #15
        string responseContent = await response.Content.ReadAsStringAsync(ct);

        var bonuses = JsonSerializer.Deserialize<List<BonusFixed>>(responseContent);

        return bonuses;
    }
}