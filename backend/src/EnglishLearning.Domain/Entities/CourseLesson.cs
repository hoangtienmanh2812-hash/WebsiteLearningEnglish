namespace EnglishLearning.Domain.Entities;

public sealed class CourseLesson
{
    public int Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string VideoUrl { get; set; } = string.Empty;
    public int Duration { get; set; }
    public int OrderIndex { get; set; }
    public bool IsActive { get; set; } = true;
    public Course? Course { get; set; }
}
