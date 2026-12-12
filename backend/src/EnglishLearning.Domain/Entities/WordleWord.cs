namespace EnglishLearning.Domain.Entities;

public sealed class WordleWord
{
    public int Id { get; set; }
    public string Word { get; set; } = string.Empty;
    public string Meaning { get; set; } = string.Empty;
    public string? Phonetic { get; set; }
    public string? Example { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAnswer { get; set; } = true;
}
