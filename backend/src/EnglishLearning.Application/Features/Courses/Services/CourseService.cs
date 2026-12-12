using EnglishLearning.Application.Features.Courses.DTOs;
using EnglishLearning.Application.Features.Courses.Interfaces;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Courses.Services;

public sealed class CourseService : ICourseService
{
    private static readonly string[] Levels = ["Beginner", "Intermediate", "Advanced"];
    private readonly ICourseRepository _repository;

    public CourseService(ICourseRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<CourseDto>> GetListAsync(
        string? search,
        string? level,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var courses = await _repository.GetListAsync(search, level, isActive, cancellationToken);
        return courses.Select(Map).ToArray();
    }

    public async Task<CourseDetailDto?> GetDetailAsync(
        int id,
        bool activeLessonsOnly,
        CancellationToken cancellationToken = default)
    {
        var course = await _repository.GetByIdAsync(id, true, activeLessonsOnly, cancellationToken);
        return course is null ? null : MapDetail(course);
    }

    public async Task<CourseDto> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCourse(request.Title, request.Description, request.ThumbnailUrl, request.Level);
        var course = new Course
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            ThumbnailUrl = request.ThumbnailUrl.Trim(),
            Level = NormalizeLevel(request.Level),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        return Map(await _repository.AddAsync(course, cancellationToken));
    }

    public async Task<CourseDto?> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken cancellationToken = default)
    {
        ValidateCourse(request.Title, request.Description, request.ThumbnailUrl, request.Level);
        var course = await _repository.GetByIdAsync(id, false, false, cancellationToken);
        if (course is null)
        {
            return null;
        }

        course.Title = request.Title.Trim();
        course.Description = request.Description.Trim();
        course.ThumbnailUrl = request.ThumbnailUrl.Trim();
        course.Level = NormalizeLevel(request.Level);
        course.IsActive = request.IsActive;
        await _repository.UpdateAsync(course, cancellationToken);
        return Map(course);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        return _repository.DeleteAsync(id, cancellationToken);
    }

    private static void ValidateCourse(string title, string description, string thumbnailUrl, string level)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 255)
            throw new ArgumentException("Tên khóa học không được để trống và không vượt quá 255 ký tự.");
        if (description is null)
            throw new ArgumentException("Mô tả khóa học không hợp lệ.");
        if (thumbnailUrl is null || thumbnailUrl.Trim().Length > 500)
            throw new ArgumentException("Đường dẫn ảnh đại diện không hợp lệ.");
        if (!Levels.Contains(NormalizeLevel(level), StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Trình độ phải là Beginner, Intermediate hoặc Advanced.");
    }

    private static string NormalizeLevel(string? level)
    {
        var normalized = level?.Trim() ?? string.Empty;
        return Levels.FirstOrDefault(
                   item => string.Equals(item, normalized, StringComparison.OrdinalIgnoreCase))
               ?? normalized;
    }

    private static CourseDto Map(Course course)
    {
        var firstLesson = course.Lessons
            .Where(lesson => lesson.IsActive)
            .OrderBy(lesson => lesson.OrderIndex)
            .ThenBy(lesson => lesson.Id)
            .FirstOrDefault();

        return new CourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            ThumbnailUrl = course.ThumbnailUrl,
            FirstLessonId = firstLesson?.Id,
            FirstLessonVideoUrl = firstLesson?.VideoUrl,
            Level = course.Level,
            IsActive = course.IsActive,
            CreatedAt = course.CreatedAt
        };
    }

    private static CourseDetailDto MapDetail(Course course) => new()
    {
        Id = course.Id,
        Title = course.Title,
        Description = course.Description,
        ThumbnailUrl = course.ThumbnailUrl,
        Level = course.Level,
        IsActive = course.IsActive,
        CreatedAt = course.CreatedAt,
        Lessons = course.Lessons
            .OrderBy(lesson => lesson.OrderIndex)
            .ThenBy(lesson => lesson.Id)
            .Select(MapLesson)
            .ToArray()
    };

    private static CourseLessonDto MapLesson(CourseLesson lesson) => new()
    {
        Id = lesson.Id,
        CourseId = lesson.CourseId,
        Title = lesson.Title,
        Description = lesson.Description,
        VideoUrl = lesson.VideoUrl,
        Duration = lesson.Duration,
        OrderIndex = lesson.OrderIndex,
        IsActive = lesson.IsActive
    };
}
