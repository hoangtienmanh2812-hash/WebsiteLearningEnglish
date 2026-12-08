using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Courses.Interfaces;

public interface ICourseRepository
{
    Task<IReadOnlyList<Course>> GetListAsync(string? search, string? level, bool? isActive, CancellationToken cancellationToken = default);
    Task<Course?> GetByIdAsync(int id, bool includeLessons, bool activeLessonsOnly, CancellationToken cancellationToken = default);
    Task<Course> AddAsync(Course course, CancellationToken cancellationToken = default);
    Task UpdateAsync(Course course, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
