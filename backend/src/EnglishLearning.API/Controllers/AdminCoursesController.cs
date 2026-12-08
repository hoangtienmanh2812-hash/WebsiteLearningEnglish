using EnglishLearning.Application.Features.Courses.DTOs;
using EnglishLearning.Application.Features.Courses.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnglishLearning.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/courses")]
public sealed class AdminCoursesController : ControllerBase
{
    private readonly ICourseService _service;

    public AdminCoursesController(ICourseService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? level,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var courses = await _service.GetListAsync(search, level, isActive, cancellationToken);
        return Ok(courses);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var course = await _service.GetDetailAsync(id, false, cancellationToken);
        return course is null
            ? NotFound(new { message = "Không tìm thấy khóa học." })
            : Ok(course);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateCourseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var course = await _service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateCourseRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var course = await _service.UpdateAsync(id, request, cancellationToken);
            return course is null
                ? NotFound(new { message = "Không tìm thấy khóa học." })
                : Ok(course);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(
        int id,
        [FromBody] bool isActive,
        CancellationToken cancellationToken)
    {
        var course = await _service.GetDetailAsync(id, false, cancellationToken);
        if (course is null)
        {
            return NotFound(new { message = "Không tìm thấy khóa học." });
        }

        var updated = await _service.UpdateAsync(id, new UpdateCourseRequest
        {
            Title = course.Title,
            Description = course.Description,
            ThumbnailUrl = course.ThumbnailUrl,
            Level = course.Level,
            IsActive = isActive
        }, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteAsync(id, cancellationToken);
        return deleted
            ? NoContent()
            : NotFound(new { message = "Không tìm thấy khóa học." });
    }
}
