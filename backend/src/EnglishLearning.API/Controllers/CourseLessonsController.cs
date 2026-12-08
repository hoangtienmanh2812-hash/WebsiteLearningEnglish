using EnglishLearning.Application.Features.Courses.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize]
[Route("api/courses/{courseId:int}/lessons")]
public sealed class CourseLessonsController : ControllerBase
{
    private readonly ICourseLessonService _service;

    public CourseLessonsController(ICourseLessonService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetActive(int courseId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetListAsync(courseId, true, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpGet("{lessonId:int}")]
    public async Task<IActionResult> GetActiveById(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken)
    {
        var lesson = await _service.GetByIdAsync(courseId, lessonId, true, cancellationToken);
        return lesson is null
            ? NotFound(new { message = "Không tìm thấy bài giảng đang hoạt động." })
            : Ok(lesson);
    }
}
