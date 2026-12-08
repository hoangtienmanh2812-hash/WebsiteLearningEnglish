using EnglishLearning.Application.Features.Courses.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize]
[Route("api/courses")]
public sealed class CoursesController : ControllerBase
{
    private readonly ICourseService _service;

    public CoursesController(ICourseService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetActive(
        [FromQuery] string? search,
        [FromQuery] string? level,
        CancellationToken cancellationToken)
    {
        var courses = await _service.GetListAsync(search, level, true, cancellationToken);
        return Ok(courses);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetail(int id, CancellationToken cancellationToken)
    {
        var course = await _service.GetDetailAsync(id, true, cancellationToken);
        if (course is null || !course.IsActive)
        {
            return NotFound(new { message = "Không tìm thấy khóa học đang hoạt động." });
        }

        return Ok(course);
    }
}
