namespace PlayerWalletApi.Tests.Domain
{
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public class TransactionTests
    {
        [Theory]
        [InlineData(-10)]
        [InlineData(0)]
        public void TransactionCreate_WithInvalidAmount_ReturnsFailedResult(decimal amount)
        {
            // Arrange
            string? transactionType = TransactionType.Debit.ToString();

            string? reference = "Test";

            Guid playerId = Guid.NewGuid();

            // Act
            Result<Transaction> result = Transaction.Create(transactionType, amount, reference, playerId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.Equal(ErrorCodes.TransactionAmountNotValid, result.Error!.Code);
            Assert.Equal(ErrorMessage.TransactionAmountNotValid, result.Error!.Message);
            Assert.Equal(ResultType.Invalid, result.Type);
        }

        [Theory]
        [InlineData("INVALID")]
        [InlineData(null)]
        public void TransactionCreate_WithInvalidTransactionType_ReturnsFailedResult(string? transactionType)
        {
            // Arrange
            decimal amount = 100.0m;

            string? reference = "Test_123";

            Guid playerId = Guid.NewGuid();

            // Act
            Result<Transaction> result = Transaction.Create(transactionType, amount, reference, playerId);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Null(result.Value);
            Assert.Equal(ErrorCodes.TransactionTypeNotValid, result.Error!.Code);
            Assert.Equal(ErrorMessage.TransactionTypeNotValid, result.Error!.Message);
            Assert.Equal(ResultType.Invalid, result.Type);
        }

        [Theory]
        [InlineData("DeBit", TransactionType.Debit)]
        [InlineData("CREDIT", TransactionType.Credit)]
        [InlineData("          credit                  ", TransactionType.Credit)]
        [InlineData("  debit   ", TransactionType.Debit)]
        [InlineData("debit", TransactionType.Debit)]
        [InlineData("credit", TransactionType.Credit)]
        public void TransactionCreate_WithValidData_ReturnsSuccessResult(string? transactionType, TransactionType expectedTransactionType)
        {
            // Arrange
            decimal amount = 105.0m;

            string? reference = "Test_123456";

            Guid playerId = Guid.NewGuid();

            // Act
            Result<Transaction> result = Transaction.Create(transactionType, amount, reference, playerId);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.Value);
            Assert.Equal(amount, result.Value!.Amount);
            Assert.Equal(reference, result.Value.Reference);
            Assert.Equal(playerId, result.Value.PlayerId);
            Assert.Equal(ResultType.Success, result.Type);
            Assert.Equal(expectedTransactionType, result.Value.Type);
        }
    }
}
