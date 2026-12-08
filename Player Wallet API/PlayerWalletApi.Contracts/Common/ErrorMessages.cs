namespace PlayerWalletApi.Contracts.Common
{
    public static class ErrorMessage
    {
        // Transaction
        public const string TransactionAmountNotValid = "The transaction amount is not valid.";

        public const string TransactionTypeNotValid = "The transaction type is not valid";

        public const string CreateTransactionNegativeBalance = "Failed to create the debit transaction. The player does not have the appropriate balance";
    }
}
