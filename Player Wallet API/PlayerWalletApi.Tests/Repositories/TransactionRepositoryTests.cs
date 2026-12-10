namespace PlayerWalletApi.Tests.Repositories
{
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;
    using PlayerWalletApi.Infrastructure.Repositories;

    public class TransactionRepositoryTests
    {
        [Fact]
        public void AddTransaction_AddsNewTransaction_ForPlayerId()
        {
            // Arrange
            var repository = new TransactionRepository();

            Guid playerId = Guid.NewGuid();

            TransactionType type = TransactionType.Credit;
            decimal amount = 200.0m;
            string? reference = "reference";

            var transaction = Transaction.Create(type.ToString(), amount, reference, playerId).Value!;

            // Act
            repository.Add(transaction);

            // Assert
            Result<IReadOnlyList<Transaction>> transactionsResult = repository.GetByPlayerId(playerId);

            Assert.True(transactionsResult.IsSuccess);
            Assert.Single(transactionsResult.Value!);

            Assert.Equal(amount, transactionsResult.Value![0].Amount);
            Assert.Equal(reference, transactionsResult.Value![0].Reference);
        }

        [Fact]
        public void GetByPlayerId_ReturnsPlayerTransactions_ReturnsSuccessResult()
        {
            // Arrange
            var repository = new TransactionRepository();

            Guid playerId = Guid.NewGuid();

            TransactionType firstType = TransactionType.Credit;
            TransactionType secondType = TransactionType.Debit;

            decimal firstAmount = 200.0m;
            decimal secondAmount = 100.0m;

            string? firstReference = "REF_1";
            string? secondReference = "REF_2";

            var firstTransaction = Transaction.Create(firstType.ToString(), firstAmount, firstReference, playerId).Value!;
            var secondTransaction = Transaction.Create(secondType.ToString(), secondAmount, secondReference, playerId).Value!;

            repository.Add(firstTransaction);
            repository.Add(secondTransaction);

            // Act
            Result<IReadOnlyList<Transaction>> transactionsResult = repository.GetByPlayerId(playerId);

            // Assert
            Assert.True(transactionsResult.IsSuccess);
            Assert.Equal(2, transactionsResult.Value!.Count);

            Assert.Equal(firstAmount, transactionsResult.Value[0].Amount);
            Assert.Equal(secondAmount, transactionsResult.Value[1].Amount);

            Assert.Equal(firstType, transactionsResult.Value[0].Type);
            Assert.Equal(secondType, transactionsResult.Value[1].Type);

            Assert.Equal(firstReference, transactionsResult.Value[0].Reference);
            Assert.Equal(secondReference, transactionsResult.Value[1].Reference);
        }

        [Fact]
        public void GetByPlayerId_ReturnsTransactionsForSpecificPlayer_ReturnsSuccessResult()
        {
            // Arrange
            var repository = new TransactionRepository();

            Guid firstPlayerId = Guid.NewGuid();
            Guid secondPlayerId = Guid.NewGuid();

            TransactionType firstType = TransactionType.Credit;
            TransactionType secondType = TransactionType.Debit;

            decimal firstAmount = 200.0m;
            decimal secondAmount = 100.0m;

            string? firstReference = "REF_1";
            string? secondReference = "REF_2";

            var firstTransaction = Transaction.Create(firstType.ToString(), firstAmount, firstReference, firstPlayerId).Value!;
            var secondTransaction = Transaction.Create(secondType.ToString(), secondAmount, secondReference, secondPlayerId).Value!;

            repository.Add(firstTransaction);
            repository.Add(secondTransaction);

            // Act
            Result<IReadOnlyList<Transaction>> transactionsResult = repository.GetByPlayerId(firstPlayerId);

            // Assert
            Assert.True(transactionsResult.IsSuccess);
            Assert.Single(transactionsResult.Value!);

            Assert.Equal(firstAmount, transactionsResult.Value![0].Amount);
            Assert.Equal(firstType, transactionsResult.Value[0].Type);
            Assert.Equal(firstReference, transactionsResult.Value[0].Reference);
        }

        [Fact]
        public void GetByPlayerId_ReturnsEmptyListForUnknownPlayer_ReturnsSuccessResult()
        {
            // Arrange 
            var repository = new TransactionRepository();

            // Act
            Result<IReadOnlyList<Transaction>> transactionsResult = repository.GetByPlayerId(Guid.NewGuid());

            Assert.True(transactionsResult.IsSuccess);
            Assert.Empty(transactionsResult.Value!);
        }

        [Fact]
        public void GetByPlayerId_ReturnsSnapshotOfPlayerTransactions_LaterAddsDoNotAffectEarlierResult_ReturnsSuccessResult()
        {
            // Arrange
            var playerId = Guid.NewGuid();

            var repository = new TransactionRepository();

            repository.Add(Transaction.Create("credit", 100m, null, playerId).Value!);

            // Act
            var snapshot = repository.GetByPlayerId(playerId).Value!;

            // Assert
            repository.Add(Transaction.Create("credit", 50m, null, playerId).Value!);

            Assert.Single(snapshot);
            Assert.Equal(2, repository.GetByPlayerId(playerId).Value!.Count);
        }

        [Fact]
        public void GetPlayerBalance_SuccessfullyReturnsPlayerBalance_ReturnsSuccessResult()
        {
            // Arrange
            var repository = new TransactionRepository();

            Guid playerId = Guid.NewGuid();

            TransactionType firstType = TransactionType.Credit;
            TransactionType secondType = TransactionType.Debit;
            TransactionType thirdType = TransactionType.Debit;

            decimal firstAmount = 500.0m;
            decimal secondAmount = 200.0m;
            decimal thirdAmount = 250.0m;

            string? firstReference = "REF_1";
            string? secondReference = "REF_2";
            string? thirdReference = "REF_3";

            var firstTransaction = Transaction.Create(firstType.ToString(), firstAmount, firstReference, playerId).Value!;
            var secondTransaction = Transaction.Create(secondType.ToString(), secondAmount, secondReference, playerId).Value!;
            var thirdTransaction = Transaction.Create(thirdType.ToString(), thirdAmount, thirdReference, playerId).Value!;

            repository.Add(firstTransaction);
            repository.Add(secondTransaction);
            repository.Add(thirdTransaction);

            // Act
            Result<decimal> playerBalanceResult  = repository.GetPlayerBalance(playerId);

            // Assert
            Assert.True(playerBalanceResult.IsSuccess);
            Assert.Equal(50.0m, playerBalanceResult.Value);
        }

        [Fact]
        public void GetPlayerBalance_ReturnsZeroWhenPlayerHasNoTransactions_ReturnsSuccessResult()
        {
            // Arrange
            var repository = new TransactionRepository();

            Guid playerId = Guid.NewGuid();

            // Act
            Result<decimal> playerBalanceResult = repository.GetPlayerBalance(playerId);

            // Assert
            Assert.True(playerBalanceResult.IsSuccess);
            Assert.Equal(0.0m, playerBalanceResult.Value);
        }
    }
}
