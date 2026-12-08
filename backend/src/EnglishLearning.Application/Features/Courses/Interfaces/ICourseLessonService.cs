using EnglishLearning.Application.Features.Courses.DTOs;

namespace EnglishLearning.Application.Features.Courses.Interfaces;

public interface ICourseLessonService
{
    Task<IReadOnlyList<CourseLessonDto>> GetListAsync(int courseId, bool activeOnly, CancellationToken cancellationToken = default);
    Task<CourseLessonDto?> GetByIdAsync(int courseId, int lessonId, bool activeOnly, CancellationToken cancellationToken = default);
    Task<CourseLessonDto> CreateAsync(int courseId, CreateCourseLessonRequest request, CancellationToken cancellationToken = default);
    Task<CourseLessonDto?> UpdateAsync(int courseId, int lessonId, UpdateCourseLessonRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int courseId, int lessonId, CancellationToken cancellationToken = default);
    Task UpdateOrderAsync(int courseId, UpdateCourseLessonOrderRequest request, CancellationToken cancellationToken = default);
}
