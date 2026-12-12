using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EnglishLearning.Infrastructure.Data;
using EnglishLearning.Application.Features.Admin.Interfaces;
using EnglishLearning.Application.Features.Progress;
using EnglishLearning.Domain.Entities;
using System.Security.Claims;

namespace EnglishLearning.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProgressController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ISystemSettingsService _systemSettingsService;

    public ProgressController(ApplicationDbContext context, ISystemSettingsService systemSettingsService)
    {
        _context = context;
        _systemSettingsService = systemSettingsService;
    }

    [HttpGet("{userId}")]
    public async Task<IActionResult> GetUserProgress(string userId)
    {
        try
        {
            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                return BadRequest(new { message = $"UserId không hợp lệ: {userId}" });
            }

            var lessons = await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.LessonType.ToLower() == "lesson")
                .OrderBy(lesson => lesson.Id)
                .Select(lesson => new { lesson.Id, lesson.Title })
                .ToListAsync();
            var userProgresses = await _context.UserProgresses
                .Where(p => p.UserId == parsedUserId)
                .ToListAsync();

            var result = new List<object>();

            for (var index = 0; index < lessons.Count; index++)
            {
                var lesson = lessons[index];
                var isDone = userProgresses.Any(progress => progress.LessonId == lesson.Id && progress.IsCompleted);
                var previousLessonDone = index == 0 || userProgresses.Any(progress =>
                    progress.LessonId == lessons[index - 1].Id && progress.IsCompleted);
                result.Add(new {
                    lessonId = lesson.Id,
                    title = lesson.Title,
                    isUnlocked = previousLessonDone,
                    isCompleted = isDone
                });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR in GetUserProgress: {ex}");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("daily-completed-count")]
    public async Task<IActionResult> GetDailyCompletedCount(CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(userIdValue, out var authenticatedUserId))
        {
            return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
        }

        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        var completedCount = await _context.UserProgresses
            .CountAsync(progress =>
                progress.UserId == authenticatedUserId &&
                progress.IsCompleted &&
                progress.LastCompletedAt >= today &&
                progress.LastCompletedAt < tomorrow,
                cancellationToken);

        return Ok(new { completedLessons = completedCount });
    }

    [Authorize]
    [HttpPost("complete")]
    public async Task<IActionResult> CompleteLesson(
        [FromBody] CompleteLessonDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(userIdValue, out var authenticatedUserId))
            {
                return Unauthorized(new { message = "Không xác định được tài khoản hiện tại." });
            }

            if (dto == null || dto.LessonId <= 0 ||
                (dto.UserId != Guid.Empty && dto.UserId != authenticatedUserId) ||
                dto.CorrectAnswers < 0 ||
                dto.TotalQuestions <= 0 ||
                dto.CorrectAnswers > dto.TotalQuestions)
            {
                return BadRequest(new { message = "Dữ liệu gửi lên không hợp lệ." });
            }

            if (!LessonPassCriteria.HasPassed(dto.CorrectAnswers, dto.TotalQuestions))
            {
                return BadRequest(new { message = "Cần trả lời đúng hơn 50% số câu để hoàn thành bài học." });
            }

            var isLesson = await _context.Lessons.AnyAsync(lesson =>
                lesson.Id == dto.LessonId && lesson.LessonType.ToLower() == "lesson");
            if (!isLesson)
            {
                return BadRequest(new { message = "Chỉ bài học thuộc loại 'lesson' mới được cập nhật tiến độ." });
            }

            var completedAt = DateTime.UtcNow;
            var progress = await _context.UserProgresses
                .FirstOrDefaultAsync(
                    p => p.UserId == authenticatedUserId && p.LessonId == dto.LessonId,
                    cancellationToken);
            var xpReward = 0;

            if (progress?.IsCompleted != true)
            {
                var user = await _context.Users.FindAsync(
                    new object?[] { authenticatedUserId },
                    cancellationToken);
                if (user is null)
                {
                    return NotFound(new { message = "Không tìm thấy người dùng." });
                }

                xpReward = await _systemSettingsService.GetXpRewardAsync(
                    SystemSettingsService.LessonCompletedXpKey);
                user.Exp += xpReward;

                if (progress is null)
                {
                    _context.UserProgresses.Add(new Domain.Entities.UserProgress
                    {
                        UserId = authenticatedUserId,
                        LessonId = dto.LessonId,
                        IsCompleted = true,
                        LastCompletedAt = completedAt
                    });
                }
                else
                {
                    progress.IsCompleted = true;
                    progress.LastCompletedAt = completedAt;
                }
            }
            else
            {
                progress.LastCompletedAt = completedAt;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return Ok(new { message = "Đã hoàn thành bài học!", xpReward });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR in CompleteLesson: {ex}");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

public class CompleteLessonDto
{
    public Guid UserId { get; set; }
    public int LessonId { get; set; }
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
}
