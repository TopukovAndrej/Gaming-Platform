namespace PlayerWalletApi.Contracts.Responses
{
    using PlayerWalletApi.Contracts.DTOs;

    public record CreateTransactionResponse(CreateTransactionDto Transaction, decimal Balance) { }
}
