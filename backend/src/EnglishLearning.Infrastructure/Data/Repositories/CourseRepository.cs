using EnglishLearning.Application.Features.Courses.Interfaces;
using EnglishLearning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnglishLearning.Infrastructure.Data.Repositories;

public sealed class CourseRepository : ICourseRepository
{
    private readonly ApplicationDbContext _context;

    public CourseRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Course>> GetListAsync(
        string? search,
        string? level,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Courses.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(course => course.Title.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(level))
        {
            query = query.Where(course => course.Level == level);
        }
        if (isActive.HasValue)
        {
            query = query.Where(course => course.IsActive == isActive.Value);
        }

        query = query.Include(course => course.Lessons
            .Where(lesson => lesson.IsActive)
            .OrderBy(lesson => lesson.OrderIndex)
            .ThenBy(lesson => lesson.Id)
            .Take(1));

        return await query
            .OrderByDescending(course => course.CreatedAt)
            .ThenBy(course => course.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Course?> GetByIdAsync(
        int id,
        bool includeLessons,
        bool activeLessonsOnly,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Course> query = _context.Courses;
        if (includeLessons)
        {
            query = activeLessonsOnly
                ? query.Include(course => course.Lessons.Where(lesson => lesson.IsActive))
                : query.Include(course => course.Lessons);
        }

        return query.AsNoTracking().SingleOrDefaultAsync(course => course.Id == id, cancellationToken);
    }

    public async Task<Course> AddAsync(Course course, CancellationToken cancellationToken = default)
    {
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(cancellationToken);
        return course;
    }

    public async Task UpdateAsync(Course course, CancellationToken cancellationToken = default)
    {
        _context.Courses.Update(course);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var course = await _context.Courses.FindAsync([id], cancellationToken);
        if (course is null)
        {
            return false;
        }

        _context.Courses.Remove(course);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
