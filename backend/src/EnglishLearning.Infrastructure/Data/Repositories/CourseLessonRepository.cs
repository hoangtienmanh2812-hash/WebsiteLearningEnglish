using EnglishLearning.Application.Features.Courses.Interfaces;
using EnglishLearning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnglishLearning.Infrastructure.Data.Repositories;

public sealed class CourseLessonRepository : ICourseLessonRepository
{
    private readonly ApplicationDbContext _context;

    public CourseLessonRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CourseLesson>> GetByCourseAsync(
        int courseId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CourseLessons
            .AsNoTracking()
            .Where(lesson => lesson.CourseId == courseId);
        if (activeOnly)
        {
            query = query.Where(lesson => lesson.IsActive);
        }

        return await query
            .OrderBy(lesson => lesson.OrderIndex)
            .ThenBy(lesson => lesson.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<CourseLesson?> GetByIdAsync(
        int courseId,
        int lessonId,
        CancellationToken cancellationToken = default)
    {
        return _context.CourseLessons
            .AsNoTracking()
            .SingleOrDefaultAsync(
                lesson => lesson.CourseId == courseId && lesson.Id == lessonId,
                cancellationToken);
    }

    public async Task<CourseLesson> AddAsync(CourseLesson lesson, CancellationToken cancellationToken = default)
    {
        _context.CourseLessons.Add(lesson);
        await _context.SaveChangesAsync(cancellationToken);
        return lesson;
    }

    public async Task UpdateAsync(CourseLesson lesson, CancellationToken cancellationToken = default)
    {
        _context.CourseLessons.Update(lesson);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(int courseId, int lessonId, CancellationToken cancellationToken = default)
    {
        var lesson = await _context.CourseLessons
            .SingleOrDefaultAsync(
                item => item.CourseId == courseId && item.Id == lessonId,
                cancellationToken);
        if (lesson is null)
        {
            return false;
        }

        _context.CourseLessons.Remove(lesson);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task UpdateOrderAsync(
        int courseId,
        IReadOnlyList<(int Id, int OrderIndex)> items,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var lessons = await _context.CourseLessons
            .Where(lesson => lesson.CourseId == courseId)
            .ToListAsync(cancellationToken);
        var lessonIds = lessons.Select(lesson => lesson.Id).ToHashSet();

        if (items.Any(item => !lessonIds.Contains(item.Id)))
        {
            throw new KeyNotFoundException("Danh sách thứ tự chứa video không thuộc khóa học.");
        }

        foreach (var (id, orderIndex) in items)
        {
            var lesson = lessons.Single(item => item.Id == id);
            lesson.OrderIndex = orderIndex;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
