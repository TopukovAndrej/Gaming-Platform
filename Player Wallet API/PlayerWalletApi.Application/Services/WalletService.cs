namespace PlayerWalletApi.Application.Services
{
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Application.Mappers;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Contracts.Requests;
    using PlayerWalletApi.Contracts.Responses;
    using PlayerWalletApi.Domain.Entities.Transactions;

    public class WalletService : IWalletService
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly Lock _lock = new();

        public WalletService(ITransactionRepository transactionRepository)
        {
            _transactionRepository = transactionRepository;
        }

        public Result<CreateTransactionResponse> CreateTransaction(Guid playerId, CreateTransactionRequest request)
        {
            lock (_lock)
            {
                Result<decimal> currentPlayerBalanceResult = _transactionRepository.GetPlayerBalance(playerId);

                if (currentPlayerBalanceResult.IsFailure)
                {
                    return Result<CreateTransactionResponse>.Failed(currentPlayerBalanceResult.Error, currentPlayerBalanceResult.Type);
                }

                Result<Transaction> transactionResult = Transaction.Create(request.Type, request.Amount, request.Reference, playerId);

                if (transactionResult.IsFailure)
                {
                    return Result<CreateTransactionResponse>.Failed(transactionResult.Error, transactionResult.Type);
                }

                if (transactionResult.Value!.Type == TransactionType.Debit && transactionResult.Value.Amount > currentPlayerBalanceResult.Value)
                {
                    return Result<CreateTransactionResponse>.Failed(new Error(ErrorCodes.CreateTransactionNegativeBalance, ErrorMessage.CreateTransactionNegativeBalance), ResultType.Invalid);
                }

                _transactionRepository.Add(transactionResult.Value);

                var createTransactionDto = new CreateTransactionDto(transactionResult.Value.Id, transactionResult.Value.Timestamp);

                return Result<CreateTransactionResponse>.Success(new CreateTransactionResponse(createTransactionDto, currentPlayerBalanceResult.Value + transactionResult.Value.SignedAmount));
            }
        }

        public Result<CurrentBalanceDto> GetCurrentBalance(Guid playerId)
        {
            Result<decimal> playerBalanceResult = _transactionRepository.GetPlayerBalance(playerId);

            if (playerBalanceResult.IsFailure)
            {
                return Result<CurrentBalanceDto>.Failed(playerBalanceResult.Error, playerBalanceResult.Type);
            }

            return Result<CurrentBalanceDto>.Success(new CurrentBalanceDto(playerId, playerBalanceResult.Value));
        }

        public Result<IReadOnlyList<TransactionDto>> GetTransactionHistory(Guid playerId)
        {
            Result<IReadOnlyList<Transaction>> transactionsResult = _transactionRepository.GetByPlayerId(playerId);

            if (transactionsResult.IsFailure)
            {
                return Result<IReadOnlyList<TransactionDto>>.Failed(transactionsResult.Error, transactionsResult.Type);
            }

            if (transactionsResult.Value!.Count == 0)
            {
                return Result<IReadOnlyList<TransactionDto>>.Success([]);
            }

            IReadOnlyList<TransactionDto> orderedTransactions = [.. transactionsResult.Value!.OrderByDescending(x => x.Timestamp).Select(x => DomainToDtoMapper.MapDomainTransactionToTransactionDto(x))];

            return Result<IReadOnlyList<TransactionDto>>.Success(orderedTransactions);
        }
    }
}
