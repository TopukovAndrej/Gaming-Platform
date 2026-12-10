namespace PlayerWalletApi.Tests.Services
{
    using Moq;
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Application.Services;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Contracts.Requests;
    using PlayerWalletApi.Contracts.Responses;
    using PlayerWalletApi.Domain.Entities.Transactions;
    using PlayerWalletApi.Infrastructure.Repositories;
    using PlayerWalletApi.Tests.Helper;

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
        public async Task CreateTransaction_ConcurrentInsertsOfTransactions_ExpectsSingleSuccessfulCreationOfTransaction_DoesNotAllowNegativeBalance()
        {
            // Arrange
            var repository = new TransactionHelperRepository(new TransactionRepository());
            var service = new WalletService(repository);

            Guid playerId = Guid.NewGuid();

            string transactionType = "debit";

            decimal firstTransactionAmount = 350.0m;
            decimal secondTransactionAmount = 300.0m;

            string firstTransactionReference = "REF";
            string? secondTransactionReference = null;

            var firstCreateTransactionRequest = new CreateTransactionRequest(Amount: firstTransactionAmount, Type: transactionType, Reference: firstTransactionReference);
            var secondCreateTransactionRequest = new CreateTransactionRequest(Amount: secondTransactionAmount, Type: transactionType, Reference: secondTransactionReference);

            service.CreateTransaction(playerId, new CreateTransactionRequest(400.0m, "credit", "INIT"));

            repository.Arm();

            var tasks = new List<Task<Result<CreateTransactionResponse>>>();

            tasks.Add(Task.Run(() => service.CreateTransaction(playerId, firstCreateTransactionRequest)));
            tasks.Add(Task.Run(() => service.CreateTransaction(playerId, secondCreateTransactionRequest)));

            // Act
            var finishedTasks = await Task.WhenAll(tasks);

            // Assert
            Assert.Equal(2, finishedTasks.Length);

            Result<CreateTransactionResponse>? successResult = finishedTasks.FirstOrDefault(x => x.IsSuccess);
            Result<CreateTransactionResponse>? failedResult = finishedTasks.FirstOrDefault(x => x.IsFailure);

            Assert.NotNull(successResult);
            Assert.NotNull(failedResult);

            Assert.Equal(ErrorCodes.CreateTransactionNegativeBalance, failedResult.Error!.Code);
            Assert.Equal(ErrorMessage.CreateTransactionNegativeBalance, failedResult.Error.Message);
        }

        [Fact]
        public void CreateTransaction_FailsToRetrievePlayerBalance_ReturnsFailedResult()
        {
            // Arrange
            const string errorCode = "GET_PLAYER_BALANCE_FAILED";
            const string errorMessage = "Get player balance failed";

            Guid playerId = Guid.NewGuid();

            Error error = new(errorCode, errorMessage);

            var createTransactionRequest = new CreateTransactionRequest(Amount: 200.0m, Type: "CREDIT", Reference: null);

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Failed(error, ResultType.NotFound));

            // Act
            Result<CreateTransactionResponse> result = _walletService.CreateTransaction(playerId, createTransactionRequest);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.Equal(error.Code, result.Error!.Code);
            Assert.Equal(error.Message, result.Error!.Message);

            _transactionRepositoryMock.Verify(x => x.Add(It.IsAny<Transaction>()), Times.Never);
        }

        [Fact]
        public void CreateTransaction_TransactionDomainCreateFails_ReturnsFailedResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            decimal playerBalance = 100.0m;

            var createTransactionRequest = new CreateTransactionRequest(Amount: 200.0m, Type: "INVALID", Reference: null);

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Success(playerBalance));

            // Act
            Result<CreateTransactionResponse> result = _walletService.CreateTransaction(playerId, createTransactionRequest);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.NotNull(result.Error);

            _transactionRepositoryMock.Verify(x => x.Add(It.IsAny<Transaction>()), Times.Never);
        }

        [Fact]
        public void CreateTransaction_DebitTransactionCausesNegativeBalance_ReturnsFailedResult()
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            var createTransactionRequest = new CreateTransactionRequest(Amount: 200.0m, Type: "Debit", Reference: null);

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Success(100.0m));

            // Act
            Result<CreateTransactionResponse> result = _walletService.CreateTransaction(playerId, createTransactionRequest);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.NotNull(result.Error);
            Assert.Equal(ErrorCodes.CreateTransactionNegativeBalance, result.Error.Code);
            Assert.Equal(ErrorMessage.CreateTransactionNegativeBalance, result.Error.Message);

            _transactionRepositoryMock.Verify(x => x.Add(It.IsAny<Transaction>()), Times.Never);
        }

        [Theory]
        [InlineData("debit")]
        [InlineData("credit")]
        public void CreateTransaction_SuccessfullyAddsTransaction_ReturnsSuccessResult(string transactionType)
        {
            // Arrange
            Guid playerId = Guid.NewGuid();

            decimal playerBalance = 400.0m;

            decimal transactionAmount = 200.0m;

            string transactionReference = "REF";

            var createTransactionRequest = new CreateTransactionRequest(Amount: transactionAmount, Type: transactionType, Reference: transactionReference);

            _transactionRepositoryMock.Setup(x => x.GetPlayerBalance(playerId))
                .Returns(Result<decimal>.Success(playerBalance));

            // Act
            Result<CreateTransactionResponse> result = _walletService.CreateTransaction(playerId, createTransactionRequest);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.NotNull(result.Value.Transaction);
            Assert.Null(result.Error);

            bool isDebitTransaction = transactionType == "debit";

            if (isDebitTransaction)
            {
                Assert.Equal(playerBalance - transactionAmount, result.Value.Balance);
            }
            else
            {
                Assert.Equal(playerBalance + transactionAmount, result.Value.Balance);
            }

            _transactionRepositoryMock.Verify(x => x.Add(It.Is<Transaction>(x => x.Amount == transactionAmount
                                                                              && x.Type == (isDebitTransaction ? TransactionType.Debit : TransactionType.Credit)
                                                                              && x.Reference == transactionReference)),
                                              Times.Once);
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
