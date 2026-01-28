using Microsoft.EntityFrameworkCore;

public class MoodsService
{
    private readonly AppDbContext _context;

    public MoodsService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Mood>> GetAllMoodsAsync()
    {
        return await _context.Mood.ToListAsync();
    }

    // NEW: Get moods for a specific user's entries
    public async Task<List<Mood>> GetMoodsByUserIdAsync(int userId)
    {
        return await _context.Mood
            .Where(m => _context.EntryMood
                .Any(em => em.MoodId == m.Id && 
                           _context.Entry
                               .Any(e => e.Id == em.EntryId && e.UserId == userId)))
            .Distinct()
            .ToListAsync();
    }

    // NEW: Get mood counts for a specific user
    public async Task<Dictionary<Mood, int>> GetMoodCountsByUserIdAsync(int userId)
    {
        var moodCounts = await _context.EntryMood
            .Where(em => _context.Entry
                .Any(e => e.Id == em.EntryId && e.UserId == userId))
            .GroupBy(em => em.MoodId)
            .Select(g => new 
            { 
                MoodId = g.Key, 
                Count = g.Count() 
            })
            .ToListAsync();

        var moods = await _context.Mood
            .Where(m => moodCounts.Select(mc => mc.MoodId).Contains(m.Id))
            .ToListAsync();

        return moods.ToDictionary(
            mood => mood,
            mood => moodCounts.FirstOrDefault(mc => mc.MoodId == mood.Id)?.Count ?? 0
        );
    }

    // NEW: Get most used moods for a specific user
    public async Task<List<Mood>> GetTopMoodsByUserIdAsync(int userId, int count = 5)
    {
        var moodCounts = await GetMoodCountsByUserIdAsync(userId);
        return moodCounts
            .OrderByDescending(mc => mc.Value)
            .Take(count)
            .Select(mc => mc.Key)
            .ToList();
    }
}