namespace PlayerWalletApi.Application.Mappers
{
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public static class DomainToDtoMapper
    {
        public static TransactionDto MapDomainTransactionToTransactionDto(Transaction transaction)
        {
            return new TransactionDto(Id: transaction.Id,
                                      Timestamp: transaction.Timestamp,
                                      Amount: transaction.Amount,
                                      TransactionType: transaction.Type.ToString(),
                                      Reference: transaction.Reference,
                                      playerId: transaction.PlayerId);
        }
    }
}
