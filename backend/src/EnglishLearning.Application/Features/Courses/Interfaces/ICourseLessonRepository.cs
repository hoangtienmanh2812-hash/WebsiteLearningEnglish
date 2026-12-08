using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Courses.Interfaces;

public interface ICourseLessonRepository
{
    Task<IReadOnlyList<CourseLesson>> GetByCourseAsync(int courseId, bool activeOnly, CancellationToken cancellationToken = default);
    Task<CourseLesson?> GetByIdAsync(int courseId, int lessonId, CancellationToken cancellationToken = default);
    Task<CourseLesson> AddAsync(CourseLesson lesson, CancellationToken cancellationToken = default);
    Task UpdateAsync(CourseLesson lesson, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int courseId, int lessonId, CancellationToken cancellationToken = default);
    Task UpdateOrderAsync(int courseId, IReadOnlyList<(int Id, int OrderIndex)> items, CancellationToken cancellationToken = default);
}
