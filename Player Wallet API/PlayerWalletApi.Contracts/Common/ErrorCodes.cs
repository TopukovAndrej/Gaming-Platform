namespace PlayerWalletApi.Contracts.Common
{
    public static class ErrorCodes
    {
        // Transaction
        public const string TransactionAmountNotValid = "TRANSACTION_AMOUNT_NOT_VALID";

        public const string TransactionTypeNotValid = "TRANSACTION_TYPE_NOT_VALID";

        public const string CreateTransactionNegativeBalance = "CREATE_TRANSACTION_NEGATIVE_BALANCE";
    }
}
