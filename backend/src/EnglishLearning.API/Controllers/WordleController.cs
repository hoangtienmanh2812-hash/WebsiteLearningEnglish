using System.Security.Claims;
using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wordle")]
public sealed class WordleController : ControllerBase
{
    private readonly IWordleGameService _gameService;

    public WordleController(IWordleGameService gameService)
    {
        _gameService = gameService;
    }

    [HttpGet("daily")]
    public async Task<IActionResult> GetDailyGame(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            return Ok(await _gameService.GetDailyGameAsync(userId, cancellationToken));
        }
        catch (WordleWordsUnavailableException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = exception.Message });
        }
    }

    [HttpPost("practice")]
    public async Task<IActionResult> StartPractice(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            return Ok(await _gameService.StartPracticeAsync(userId, cancellationToken));
        }
        catch (WordleWordsUnavailableException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = exception.Message });
        }
    }

    [HttpGet("games/{gameId:guid}")]
    public IActionResult GetGame(Guid gameId)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            return Ok(_gameService.GetGame(userId, gameId));
        }
        catch (WordleGameNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPost("games/{gameId:guid}/guesses")]
    public async Task<IActionResult> SubmitGuess(
        Guid gameId,
        [FromBody] SubmitWordleGuessRequest? request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            var response = await _gameService.SubmitGuessAsync(
                userId,
                gameId,
                request?.Guess,
                cancellationToken);
            return Ok(response);
        }
        catch (WordleGameNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (WordleGuessRejectedException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (WordDictionaryUnavailableException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = exception.Message });
        }
        catch (WordleSubmissionInProgressException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (WordleGameFinishedException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return Guid.TryParse(userIdValue, out userId);
    }
}

public sealed record SubmitWordleGuessRequest(string? Guess);
