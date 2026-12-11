using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Text.Json;

/// <summary>
/// Renamed to BonusFixed to avoid naming collisions
/// #10 - changed the class to record to ensure data immutability
/// Id should required and so should Amount be, for the IsActive property, in the current scenario, we assume all bonuses are active
/// </summary>
public record BonusFixed
{
    public required string Id { get; init; }

    public required decimal Amount { get; init; }

    public bool IsActive { get; init; } = true; // Deserialization should allow data without IsActive, provided external API contract returns only active bonuses, defaulting to true if omitted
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

    // #13
    private readonly ILogger<BonusServiceFixed> _logger;

    private static readonly JsonSerializerOptions DefaultSerializationOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public BonusServiceFixed(HttpClient httpClient, string bonusApiUrl, ILogger<BonusServiceFixed> logger)
    {
        _httpClient = httpClient;

        // #1
        _bonusApiUrl = bonusApiUrl;

        _logger = logger;
    }

    // #14
    public async Task<List<BonusFixed>> GetActiveBonuses(string playerId, CancellationToken ct = default)
    {
        // #11
        if (string.IsNullOrWhiteSpace(playerId))
        {
            _logger.LogError("Player ID: {ID} is invalid.", playerId);

            throw new ArgumentException("Invalid player ID");
        }

        string uri = $"{_bonusApiUrl}/api/bonuses/active/{Uri.EscapeDataString(playerId)}";

        // #2, #14, #12
        using var response = await _httpClient.GetAsync(uri, ct);

        if (!response.IsSuccessStatusCode)
        {
            // #3, #4
            _logger.LogError("Failed to get active bonus data for player ID: {ID}.", playerId);

            throw new BonusException(response.StatusCode, "Failed to retrieve active bonus data");
        }

        // #15
        string responseContent = await response.Content.ReadAsStringAsync(ct);

        List<BonusFixed>? bonuses;

        // #5
        try
        {
            // #6
            bonuses = JsonSerializer.Deserialize<List<BonusFixed>>(responseContent, DefaultSerializationOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Active bonus response contains invalid payload for player ID: {ID}.", playerId);

            throw new BonusException(HttpStatusCode.BadGateway, "JSON body contains invalid or incomplete data.", ex);
        }

        // #7, #8 - decided to treat null body as an external API issue - reason: payload should be an empty list, null may mean player ID not found or no bonuses found
        if (bonuses is null)
        {
            _logger.LogError("Null received for active bonus payload for player ID: {ID}", playerId);

            throw new BonusException(HttpStatusCode.BadGateway, "Active bonuses payload is null.");
        }

        return bonuses;
    }
}