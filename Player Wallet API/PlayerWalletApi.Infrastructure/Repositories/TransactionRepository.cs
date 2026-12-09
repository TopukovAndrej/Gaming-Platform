namespace PlayerWalletApi.Infrastructure.Repositories
{
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public class TransactionRepository : ITransactionRepository
    {
        private readonly Dictionary<Guid, List<Transaction>> _transactions;

        private readonly Lock _lock;

        public TransactionRepository()
        {
            _transactions = [];
            _lock = new();
        }

        public void Add(Transaction transaction)
        {
            lock (_lock)
            {
                if (!_transactions.TryGetValue(transaction.PlayerId, out List<Transaction> playerTransactions))
                {
                    _transactions[transaction.PlayerId] = [transaction];
                }
                else
                {
                    playerTransactions.Add(transaction);
                }
            }
        }

        public Result<IReadOnlyList<Transaction>> GetByPlayerId(Guid playerId)
        {
            lock (_lock)
            {
                IReadOnlyList<Transaction> playerTransactions = _transactions.GetValueOrDefault(key: playerId)?.ToList() ?? [];

                return Result<IReadOnlyList<Transaction>>.Success(playerTransactions);
            }
        }

        public Result<decimal> GetPlayerBalance(Guid playerId)
        {
            lock (_lock)
            {
                decimal balance = 0m;

                IReadOnlyList<Transaction> playerTransactions = _transactions.GetValueOrDefault(key: playerId)?.ToList() ?? [];

                // Balance calculation logic is moved in the repo on purpose, mimicking a SQL query that calculates it from the database
                // SignedAmount is defined and set by Domain, repo just aggregates data
                foreach (var transaction in playerTransactions)
                {
                    balance += transaction.SignedAmount;
                }

                return Result<decimal>.Success(balance);
            }
        }
    }
}
