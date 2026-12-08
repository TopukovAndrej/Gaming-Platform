namespace PlayerWalletApi.Domain.Entities.Transactions
{
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public class Transaction
    {
        public Guid Id { get; private set; }

        public TransactionType Type { get; private set; }

        public decimal Amount { get; private set; }

        public string? Reference { get; private set; }

        public DateTime Timestamp { get; private set; }

        public Guid PlayerId { get; private set; }

        public decimal SignedAmount => Type == TransactionType.Credit ? Amount : -Amount;

        private Transaction(Guid id, TransactionType type, decimal amount, string? reference, DateTime timestamp, Guid playerId)
        {
            Id = id;
            Type = type;
            Amount = amount;
            Reference = reference;
            Timestamp = timestamp;
            PlayerId = playerId;
        }

        public static Result<Transaction> Create(string? transactionType, decimal amount, string? reference, Guid playerId)
        {
            if (amount <= 0)
            {
                return Result<Transaction>.Failed(new Error(ErrorCodes.TransactionAmountNotValid, ErrorMessage.TransactionAmountNotValid), ResultType.Invalid);
            }

            TransactionType? type = GetTransactionType(transactionType);

            if (type is null)
            {
                return Result<Transaction>.Failed(new Error(ErrorCodes.TransactionTypeNotValid, ErrorMessage.TransactionTypeNotValid), ResultType.Invalid);
            }

            Transaction transaction = new(id: Guid.NewGuid(),
                                          type: type.Value,
                                          amount: amount,
                                          reference: reference,
                                          timestamp: DateTime.UtcNow,
                                          playerId: playerId);

            return Result<Transaction>.Success(transaction);
        }

        private static TransactionType? GetTransactionType(string? transactionType)
        {
            if (transactionType is null)
            {
                return null;
            }

            return transactionType.Trim().ToLowerInvariant() switch
            {
                "debit" => (TransactionType?)TransactionType.Debit,
                "credit" => (TransactionType?)TransactionType.Credit,
                _ => null,
            };
        }
    }
}
