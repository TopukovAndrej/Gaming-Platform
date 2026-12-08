namespace PlayerWalletApi.Contracts.DTOs
{
    public record TransactionDto(Guid Id, DateTime Timestamp, decimal Amount, string TransactionType, string? Reference, Guid playerId) { }
}
