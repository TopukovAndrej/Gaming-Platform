namespace PlayerWalletApi.Application.Interfaces
{
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Contracts.Requests;
    using PlayerWalletApi.Contracts.Responses;

    public interface IWalletService
    {
        Result<CreateTransactionResponse> CreateTransaction(Guid playerId, CreateTransactionRequest request);

        Result<CurrentBalanceDto> GetCurrentBalance(Guid playerId);

        Result<IReadOnlyList<TransactionDto>> GetTransactionHistory(Guid playerId);
    }
}
