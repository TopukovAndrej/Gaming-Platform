namespace PlayerWalletApi.Application.Interfaces
{
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public interface ITransactionRepository
    {
        void Add(Transaction transaction);

        Result<IReadOnlyList<Transaction>> GetByPlayerId(Guid playerId);

        Result<decimal> GetPlayerBalance(Guid playerId);
    }
}
