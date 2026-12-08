namespace PlayerWalletApi.Contracts.Requests
{
    public record CreateTransactionRequest(decimal Amount, string? Type, string? Reference) { }
}
