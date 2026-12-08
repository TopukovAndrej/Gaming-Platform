namespace PlayerWalletApi.Contracts.DTOs
{
    public record CurrentBalanceDto(Guid PlayerId, decimal Balance) { }
}
