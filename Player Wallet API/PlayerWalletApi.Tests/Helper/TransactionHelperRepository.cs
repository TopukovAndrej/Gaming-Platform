namespace PlayerWalletApi.Tests.Helper
{
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public sealed class TransactionHelperRepository : ITransactionRepository
    {
        private readonly ITransactionRepository _inner;
        private readonly ManualResetEventSlim _gate = new(false);
        private int _arrived;
        private int _armed;

        public TransactionHelperRepository(ITransactionRepository inner) => _inner = inner;

        public void Arm() => Volatile.Write(ref _armed, 1);

        /// <summary>
        /// Helper method added to test the race condition
        /// Thread A arrives and waits 2 seconds for Thread B
        /// Since A uses the CreateTransaction() service lock, B is blocked (until A releases the lock)
        /// A reads the balance, waits for two seconds, the gate times out, then A adds the new transaction
        /// B arrives after A (lock is released by A), reads the new balance and updates/fails accordingly
        /// If no lock was added in the service method, both would arrive in a short period and both would read the same values
        /// Method added only to test the concurrency insert of transactions
        /// </summary>
        /// <param name="playerId"></param>
        /// <returns></returns>
        public Result<decimal> GetPlayerBalance(Guid playerId)
        {
            var result = _inner.GetPlayerBalance(playerId);

            if (Volatile.Read(ref _armed) == 1 && Interlocked.Increment(ref _arrived) == 2)
            {
                _gate.Set();
            }

            if (Volatile.Read(ref _armed) == 1)
            {
                _gate.Wait(TimeSpan.FromSeconds(2));
            }

            return result;
        }

        public void Add(Transaction t) => _inner.Add(t);
        public Result<IReadOnlyList<Transaction>> GetByPlayerId(Guid id) => _inner.GetByPlayerId(id);
    }
}
