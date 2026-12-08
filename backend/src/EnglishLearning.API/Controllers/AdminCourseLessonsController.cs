using EnglishLearning.Application.Features.Courses.DTOs;
using EnglishLearning.Application.Features.Courses.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/courses/{courseId:int}/lessons")]
public sealed class AdminCourseLessonsController : ControllerBase
{
    private readonly ICourseLessonService _service;

    public AdminCourseLessonsController(ICourseLessonService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(int courseId, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetListAsync(courseId, false, cancellationToken));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpGet("{lessonId:int}")]
    public async Task<IActionResult> GetById(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken)
    {
        var lesson = await _service.GetByIdAsync(courseId, lessonId, false, cancellationToken);
        return lesson is null
            ? NotFound(new { message = "Không tìm thấy bài giảng." })
            : Ok(lesson);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        int courseId,
        [FromBody] CreateCourseLessonRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var lesson = await _service.CreateAsync(courseId, request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { courseId, lessonId = lesson.Id }, lesson);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPut("{lessonId:int}")]
    public async Task<IActionResult> Update(
        int courseId,
        int lessonId,
        [FromBody] UpdateCourseLessonRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var lesson = await _service.UpdateAsync(courseId, lessonId, request, cancellationToken);
            return lesson is null
                ? NotFound(new { message = "Không tìm thấy bài giảng." })
                : Ok(lesson);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPatch("{lessonId:int}/active")]
    public async Task<IActionResult> SetActive(
        int courseId,
        int lessonId,
        [FromBody] bool isActive,
        CancellationToken cancellationToken)
    {
        var lesson = await _service.GetByIdAsync(courseId, lessonId, false, cancellationToken);
        if (lesson is null)
        {
            return NotFound(new { message = "Không tìm thấy bài giảng." });
        }

        var updated = await _service.UpdateAsync(courseId, lessonId, new UpdateCourseLessonRequest
        {
            Title = lesson.Title,
            Description = lesson.Description,
            VideoUrl = lesson.VideoUrl,
            Duration = lesson.Duration,
            OrderIndex = lesson.OrderIndex,
            IsActive = isActive
        }, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("order")]
    public async Task<IActionResult> UpdateOrder(
        int courseId,
        [FromBody] UpdateCourseLessonOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            await _service.UpdateOrderAsync(courseId, request, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("{lessonId:int}")]
    public async Task<IActionResult> Delete(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(courseId, lessonId, cancellationToken);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy bài giảng." });
    }
}
