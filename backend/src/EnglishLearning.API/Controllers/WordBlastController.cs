using System.Security.Claims;
using EnglishLearning.Application.Features.WordBlast;
using EnglishLearning.Application.Features.WordBlast.DTOs;
using EnglishLearning.Application.Features.WordBlast.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize]
[Route("api/wordblast")]
public sealed class WordBlastController : ControllerBase
{
    private readonly IWordBlastGameService _gameService;

    public WordBlastController(IWordBlastGameService gameService)
    {
        _gameService = gameService;
    }

    [HttpPost("games")]
    public async Task<IActionResult> StartGame(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            return Ok(await _gameService.StartGameAsync(userId, cancellationToken));
        }
        catch (WordBlastWordsUnavailableException exception)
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
        catch (WordBlastGameNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpPost("games/{gameId:guid}/shots")]
    public IActionResult Shoot(
        Guid gameId,
        [FromBody] WordBlastShotRequest? request)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        if (request is null || request.OptionId == Guid.Empty)
        {
            return BadRequest(new { message = "Mục tiêu bắn không hợp lệ." });
        }

        try
        {
            return Ok(_gameService.Shoot(userId, gameId, request.OptionId));
        }
        catch (WordBlastGameNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (WordBlastInvalidOptionException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (WordBlastGameFinishedException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (WordBlastQuestionAlreadyResolvedException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPost("games/{gameId:guid}/next")]
    public IActionResult Advance(Guid gameId)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        try
        {
            return Ok(_gameService.Advance(userId, gameId));
        }
        catch (WordBlastGameNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (WordBlastQuestionNotExpiredException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (WordBlastGameFinishedException exception)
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
