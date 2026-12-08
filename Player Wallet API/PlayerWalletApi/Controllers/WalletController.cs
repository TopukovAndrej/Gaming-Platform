namespace PlayerWalletApi.Controllers
{
    using Microsoft.AspNetCore.Mvc;
    using PlayerWalletApi.Application.Interfaces;
    using PlayerWalletApi.Common;
    using PlayerWalletApi.Contracts.Common;
    using PlayerWalletApi.Contracts.DTOs;
    using PlayerWalletApi.Contracts.Requests;
    using PlayerWalletApi.Contracts.Responses;

    [ApiController]
    [Route("/api/players")]
    public class WalletController : ControllerBase
    {
        private readonly IWalletService _walletService;

        public WalletController(IWalletService walletService)
        {
            _walletService = walletService;
        }

        [HttpPost]
        [Route("{playerId:guid}/transactions")]
        public IActionResult CreateTransaction([FromRoute] Guid playerId, [FromBody] CreateTransactionRequest request)
        {
            Result<CreateTransactionResponse> result = _walletService.CreateTransaction(playerId, request);

            if (result.IsFailure)
            {
                return StatusCode(statusCode: ResultTypeMapper.MapToHttpStatusCode(resultType: result.Type), value: result.Error);
            }

            return Ok(result.Value);
        }

        [HttpGet]
        [Route("{playerId:guid}/balance")]
        public IActionResult GetCurrentBalance([FromRoute] Guid playerId)
        {
            Result<CurrentBalanceDto> result = _walletService.GetCurrentBalance(playerId);

            if (result.IsFailure)
            {
                return StatusCode(statusCode: ResultTypeMapper.MapToHttpStatusCode(resultType: result.Type), value: result.Error);
            }

            return Ok(result.Value);
        }

        [HttpGet]
        [Route("{playerId:guid}/transactions")]
        public IActionResult GetTransactionHistory([FromRoute] Guid playerId)
        {
            Result<IReadOnlyList<TransactionDto>> result = _walletService.GetTransactionHistory(playerId);

            if (result.IsFailure)
            {
                return StatusCode(statusCode: ResultTypeMapper.MapToHttpStatusCode(resultType: result.Type), value: result.Error);
            }

            return Ok(result.Value);
        }
    }
}
