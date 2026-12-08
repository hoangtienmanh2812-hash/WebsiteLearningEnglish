using EnglishLearning.Application.Features.Courses.DTOs;
using EnglishLearning.Application.Features.Courses.Interfaces;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Courses.Services;

public sealed class CourseLessonService : ICourseLessonService
{
    private readonly ICourseRepository _courseRepository;
    private readonly ICourseLessonRepository _lessonRepository;

    public CourseLessonService(
        ICourseRepository courseRepository,
        ICourseLessonRepository lessonRepository)
    {
        _courseRepository = courseRepository;
        _lessonRepository = lessonRepository;
    }

    public async Task<IReadOnlyList<CourseLessonDto>> GetListAsync(
        int courseId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        await EnsureCourseExistsAsync(courseId, cancellationToken);
        var lessons = await _lessonRepository.GetByCourseAsync(courseId, activeOnly, cancellationToken);
        return lessons.Select(Map).ToArray();
    }

    public async Task<CourseLessonDto?> GetByIdAsync(
        int courseId,
        int lessonId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        var lesson = await _lessonRepository.GetByIdAsync(courseId, lessonId, cancellationToken);
        if (lesson is null || (activeOnly && !lesson.IsActive))
        {
            return null;
        }

        return Map(lesson);
    }

    public async Task<CourseLessonDto> CreateAsync(
        int courseId,
        CreateCourseLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCourseExistsAsync(courseId, cancellationToken);
        ValidateLesson(request.Title, request.Description, request.VideoUrl, request.Duration, request.OrderIndex);
        var lesson = new CourseLesson
        {
            CourseId = courseId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            VideoUrl = request.VideoUrl.Trim(),
            Duration = request.Duration,
            OrderIndex = request.OrderIndex,
            IsActive = request.IsActive
        };

        return Map(await _lessonRepository.AddAsync(lesson, cancellationToken));
    }

    public async Task<CourseLessonDto?> UpdateAsync(
        int courseId,
        int lessonId,
        UpdateCourseLessonRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateLesson(request.Title, request.Description, request.VideoUrl, request.Duration, request.OrderIndex);
        var lesson = await _lessonRepository.GetByIdAsync(courseId, lessonId, cancellationToken);
        if (lesson is null)
        {
            return null;
        }

        lesson.Title = request.Title.Trim();
        lesson.Description = request.Description.Trim();
        lesson.VideoUrl = request.VideoUrl.Trim();
        lesson.Duration = request.Duration;
        lesson.OrderIndex = request.OrderIndex;
        lesson.IsActive = request.IsActive;
        await _lessonRepository.UpdateAsync(lesson, cancellationToken);
        return Map(lesson);
    }

    public Task<bool> DeleteAsync(int courseId, int lessonId, CancellationToken cancellationToken = default)
    {
        return _lessonRepository.DeleteAsync(courseId, lessonId, cancellationToken);
    }

    public async Task UpdateOrderAsync(
        int courseId,
        UpdateCourseLessonOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureCourseExistsAsync(courseId, cancellationToken);
        if (request.Lessons.Count == 0)
        {
            throw new ArgumentException("Danh sách thứ tự video không được để trống.");
        }

        var items = request.Lessons
            .Select(item => (item.Id, item.OrderIndex))
            .ToArray();
        if (items.Any(item => item.OrderIndex < 1))
        {
            throw new ArgumentException("Thứ tự video phải bắt đầu từ 1.");
        }
        if (items.Select(item => item.OrderIndex).Distinct().Count() != items.Length)
        {
            throw new ArgumentException("Thứ tự video không được trùng nhau.");
        }
        if (items.Select(item => item.Id).Distinct().Count() != items.Length)
        {
            throw new ArgumentException("Danh sách video cập nhật thứ tự không được trùng.");
        }

        await _lessonRepository.UpdateOrderAsync(courseId, items, cancellationToken);
    }

    private async Task EnsureCourseExistsAsync(int courseId, CancellationToken cancellationToken)
    {
        if (await _courseRepository.GetByIdAsync(courseId, false, false, cancellationToken) is null)
        {
            throw new KeyNotFoundException("Không tìm thấy khóa học.");
        }
    }

    private static void ValidateLesson(
        string title,
        string description,
        string videoUrl,
        int duration,
        int orderIndex)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 255)
            throw new ArgumentException("Tên bài giảng không được để trống và không vượt quá 255 ký tự.");
        if (string.IsNullOrWhiteSpace(videoUrl) || videoUrl.Trim().Length > 500)
            throw new ArgumentException("Đường dẫn video không được để trống và không vượt quá 500 ký tự.");
        if (description is null)
            throw new ArgumentException("Mô tả bài giảng không hợp lệ.");
        if (duration < 0)
            throw new ArgumentException("Thời lượng video không được âm.");
        if (orderIndex < 1)
            throw new ArgumentException("Thứ tự hiển thị phải bắt đầu từ 1.");
    }

    private static CourseLessonDto Map(CourseLesson lesson) => new()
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
