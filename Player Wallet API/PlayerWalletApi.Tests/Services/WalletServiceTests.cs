namespace PlayerWalletApi.Tests.Services
{
    using Moq;
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Application.Services;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public class WalletServiceTests
    {
        private readonly Mock<ITransactionRepository> _transactionRepositoryMock;
        private readonly WalletService _walletService;

        public WalletServiceTests()
        {
            _transactionRepositoryMock = new Mock<ITransactionRepository>();
            _walletService = new WalletService(_transactionRepositoryMock.Object);
        }

        [Fact]
        public void GetCurrentBalance_FailsToRetrievePlayerBalance_ReturnsFailedResult()
        {
            // Arrange
            const string errorCode = "GET_PLAYER_BALANCE_FAILED";
            const string errorMessage = "Get player balance failed";

            Guid playerId = Guid.NewGuid();

            Error error = new(errorCode, errorMessage);

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Failed(error, ResultType.NotFound));

            // Act
            Result<CurrentBalanceDto> result = _walletService.GetCurrentBalance(playerId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.Equal(error.Code, result.Error!.Code);
            Assert.Equal(error.Message, result.Error!.Message);
        }

        [Fact]
        public void GetCurrentBalance_SuccessfullyReturnsPlayerBalance_ReturnsSuccessResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();
            decimal balance = 100.0m;

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Success(balance));

            // Act
            Result<CurrentBalanceDto> result = _walletService.GetCurrentBalance(playerId);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.Equal(playerId, result.Value.PlayerId);
            Assert.Equal(balance, result.Value.Balance);
        }

        [Fact]
        public void GetTransactionHistory_FailsToRetrievePlayerTransactions_ReturnsFailedResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            const string errorCode = "GET_BY_PLAYER_ID";
            const string errorMessage = "Get by player ID failed";

            Error error = new(errorCode, errorMessage);

            _transactionRepositoryMock.Setup(x => x.GetByPlayerId(playerId))
                .Returns(Result<IReadOnlyList<Transaction>>.Failed(error, ResultType.NotFound));

            // Act
            Result<IReadOnlyList<TransactionDto>> result = _walletService.GetTransactionHistory(playerId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.Equal(error.Code, result.Error!.Code);
            Assert.Equal(error.Message, result.Error.Message);
        }

        [Fact]
        public void GetTransactionHistory_PlayerHasNoTransactions_ReturnsSuccessResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            _transactionRepositoryMock.Setup(x => x.GetByPlayerId(playerId))
                .Returns(Result<IReadOnlyList<Transaction>>.Success([]));

            // Act
            Result<IReadOnlyList<TransactionDto>> result = _walletService.GetTransactionHistory(playerId);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.Empty(result.Value);
        }

        [Fact]
        public void GetTransactionHistory_ReturnsAndSortsPlayerTransactions_ReturnsSuccessResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            var transactions = new List<Transaction>()
            {
                Transaction.Create("credit", 10.0m, "TEST1", playerId).Value!, // First created transaction (DateTime.UtcNow)
            };

            Thread.Sleep(15); // Minor delay added so that DateTime.UtcNow will certainly return a later timestamp for the second transaction

            transactions.Add(Transaction.Create("debit", 5.0m, "TEST2", playerId).Value!);

            _transactionRepositoryMock.Setup(x => x.GetByPlayerId(playerId))
                .Returns(Result<IReadOnlyList<Transaction>>.Success(transactions));

            // Act
            Result<IReadOnlyList<TransactionDto>> result = _walletService.GetTransactionHistory(playerId);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.NotEmpty(result.Value);
            Assert.Equal(transactions[0].Id, result.Value[1].Id); // result returns the first transaction as second (order - latest first)
            Assert.Equal(transactions[1].Id, result.Value[0].Id);
        }
    }
}
