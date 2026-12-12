namespace EnglishLearning.Application.Features.Courses.DTOs;

public sealed class CourseDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public int? FirstLessonId { get; init; }
    public string? FirstLessonVideoUrl { get; init; }
    public string Level { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class CourseDetailDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string Level { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public IReadOnlyList<CourseLessonDto> Lessons { get; init; } = Array.Empty<CourseLessonDto>();
}

public sealed class CreateCourseRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string Level { get; init; } = "Beginner";
    public bool IsActive { get; init; } = true;
}

public sealed class UpdateCourseRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public string Level { get; init; } = "Beginner";
    public bool IsActive { get; init; }
}

public sealed class CourseLessonDto
{
    public int Id { get; init; }
    public int CourseId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string VideoUrl { get; init; } = string.Empty;
    public int Duration { get; init; }
    public int OrderIndex { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CreateCourseLessonRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string VideoUrl { get; init; } = string.Empty;
    public int Duration { get; init; }
    public int OrderIndex { get; init; }
    public bool IsActive { get; init; } = true;
}

public sealed class UpdateCourseLessonRequest
{
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string VideoUrl { get; init; } = string.Empty;
    public int Duration { get; init; }
    public int OrderIndex { get; init; }
    public bool IsActive { get; init; }
}

public sealed class UpdateCourseLessonOrderRequest
{
    public IReadOnlyList<CourseLessonOrderItem> Lessons { get; init; } = Array.Empty<CourseLessonOrderItem>();
}

public sealed class CourseLessonOrderItem
{
    public int Id { get; init; }
    public int OrderIndex { get; init; }
}
