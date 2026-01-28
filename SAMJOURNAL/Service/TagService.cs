using Microsoft.EntityFrameworkCore;

public class TagsService
{
    private readonly AppDbContext _context;

    public TagsService(AppDbContext context)
    {
        _context = context;
    }

    // Get all tags from the database
    public async Task<List<Tag>> GetAllTagsAsync()
    {
        return await _context.Tag.ToListAsync();
    }

    // NEW: Get tags for a specific user's entries
    public async Task<List<Tag>> GetTagsByUserIdAsync(int userId)
    {
        // Get tags that are associated with entries belonging to the user
        return await _context.Tag
            .Where(t => _context.EntryTag
                .Any(et => et.TagId == t.Id && 
                      _context.Entry
                          .Any(e => e.Id == et.EntryId && e.UserId == userId)))
            .Distinct()
            .ToListAsync();
    }

    // NEW: Get tags with count for a specific user
    public async Task<Dictionary<Tag, int>> GetTagCountsByUserIdAsync(int userId)
    {
        var tagCounts = await _context.EntryTag
            .Where(et => _context.Entry
                .Any(e => e.Id == et.EntryId && e.UserId == userId))
            .GroupBy(et => et.TagId)
            .Select(g => new 
            { 
                TagId = g.Key, 
                Count = g.Count() 
            })
            .ToListAsync();

        var tags = await _context.Tag
            .Where(t => tagCounts.Select(tc => tc.TagId).Contains(t.Id))
            .ToListAsync();

        return tags.ToDictionary(
            tag => tag,
            tag => tagCounts.FirstOrDefault(tc => tc.TagId == tag.Id)?.Count ?? 0
        );
    }

    // NEW: Get most used tags for a specific user
    public async Task<List<Tag>> GetTopTagsByUserIdAsync(int userId, int count = 5)
    {
        var tagCounts = await GetTagCountsByUserIdAsync(userId);
        return tagCounts
            .OrderByDescending(tc => tc.Value)
            .Take(count)
            .Select(tc => tc.Key)
            .ToList();
    }
}