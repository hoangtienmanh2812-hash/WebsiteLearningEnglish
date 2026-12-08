using EnglishLearning.Application.Features.Courses.DTOs;

namespace EnglishLearning.Application.Features.Courses.Interfaces;

public interface ICourseService
{
    Task<IReadOnlyList<CourseDto>> GetListAsync(string? search, string? level, bool? isActive, CancellationToken cancellationToken = default);
    Task<CourseDetailDto?> GetDetailAsync(int id, bool activeLessonsOnly, CancellationToken cancellationToken = default);
    Task<CourseDto> CreateAsync(CreateCourseRequest request, CancellationToken cancellationToken = default);
    Task<CourseDto?> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
