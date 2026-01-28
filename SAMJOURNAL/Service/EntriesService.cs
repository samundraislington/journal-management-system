using Microsoft.EntityFrameworkCore;

public class EntryService
{
    private readonly AppDbContext _db;

    public EntryService(AppDbContext dbContext)
    {
        _db = dbContext;
    }

    // Existing method - OK
    public async Task<Entry?> CreateEntryAsync(
        int userId,
        string heading,
        string content,
        int? mainMoodId = null,
        int? secondaryMoodId = null,
        List<int>? extraMoodIds = null,
        List<int>? associatedTagIds = null)
    {
        var newEntry = new Entry
        {
            UserId = userId,
            Title = heading,
            Content = content,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Entry.Add(newEntry);
        await _db.SaveChangesAsync();

        var moodLinks = new List<EntryMood>();

        if (mainMoodId.HasValue)
        {
            moodLinks.Add(new EntryMood
            {
                EntryId = newEntry.Id,
                MoodId = mainMoodId.Value,
                RelationshipType = "primary",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (secondaryMoodId.HasValue)
        {
            moodLinks.Add(new EntryMood
            {
                EntryId = newEntry.Id,
                MoodId = secondaryMoodId.Value,
                RelationshipType = "secondary",
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        if (extraMoodIds != null)
        {
            moodLinks.AddRange(
                extraMoodIds
                    .Distinct()
                    .Where(id => id != mainMoodId && id != secondaryMoodId)
                    .Select(id => new EntryMood
                    {
                        EntryId = newEntry.Id,
                        MoodId = id,
                        RelationshipType = "secondary",
                        CreatedAtUtc = DateTime.UtcNow
                    })
            );
        }

        if (moodLinks.Any())
        {
            _db.EntryMood.AddRange(moodLinks);
        }

        if (associatedTagIds != null && associatedTagIds.Any())
        {
            var tagLinks = associatedTagIds.Select(id => new EntryTag
            {
                EntryId = newEntry.Id,
                TagId = id,
                CreatedAtUtc = DateTime.UtcNow
            });

            _db.EntryTag.AddRange(tagLinks);
        }

        await _db.SaveChangesAsync();
        return newEntry;
    }

    // FIXED: Add this method to get entries for specific user
    public async Task<List<Entry>> GetEntriesByUserIdAsync(int userId)
    {
        return await _db.Entry
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync();
    }

    // WARNING: This returns ALL entries for ALL users - use carefully!
    public async Task<List<Entry>> GetAllEntriesAsync()
    {
        return await _db.Entry
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync();
    }

    // FIXED: Add this method to get entry moods for specific user
    public async Task<List<EntryMood>> GetEntryMoodsByUserIdAsync(int userId)
    {
        return await _db.EntryMood
            .Where(em => _db.Entry.Any(e => e.Id == em.EntryId && e.UserId == userId))
            .ToListAsync();
    }

    public async Task<List<EntryMood>> GetAllEntryMoodsAsync()
    {
        return await _db.EntryMood.ToListAsync();
    }

    // FIXED: Add this method to modify only user's own entries
    public async Task<bool> ModifyUserEntryAsync(
        int entryId,
        int userId, // Add user ID parameter for security
        string heading,
        string content,
        int? mainMoodId = null,
        int? secondaryMoodId = null,
        List<int>? extraMoodIds = null,
        List<int>? associatedTagIds = null)
    {
        // First check if this entry belongs to the user
        var entryToUpdate = await _db.Entry
            .FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == userId);
        
        if (entryToUpdate == null) return false;

        entryToUpdate.Title = heading;
        entryToUpdate.Content = content;
        entryToUpdate.CreatedAtUtc = DateTime.UtcNow;

        var existingMoodLinks = _db.EntryMood.Where(em => em.EntryId == entryId);
        var existingTagLinks = _db.EntryTag.Where(et => et.EntryId == entryId);

        _db.EntryMood.RemoveRange(existingMoodLinks);
        _db.EntryTag.RemoveRange(existingTagLinks);

        var moodLinks = new List<EntryMood>();

        if (mainMoodId.HasValue)
            moodLinks.Add(new EntryMood
            {
                EntryId = entryToUpdate.Id,
                MoodId = mainMoodId.Value,
                RelationshipType = "primary",
                CreatedAtUtc = DateTime.UtcNow
            });

        if (secondaryMoodId.HasValue)
            moodLinks.Add(new EntryMood
            {
                EntryId = entryToUpdate.Id,
                MoodId = secondaryMoodId.Value,
                RelationshipType = "secondary",
                CreatedAtUtc = DateTime.UtcNow
            });

        if (extraMoodIds != null)
        {
            moodLinks.AddRange(extraMoodIds.Select(id => new EntryMood
            {
                EntryId = entryToUpdate.Id,
                MoodId = id,
                RelationshipType = "additional",
                CreatedAtUtc = DateTime.UtcNow
            }));
        }

        if (moodLinks.Any())
            _db.EntryMood.AddRange(moodLinks);

        if (associatedTagIds != null && associatedTagIds.Any())
        {
            var tagLinks = associatedTagIds.Select(id => new EntryTag
            {
                EntryId = entryToUpdate.Id,
                TagId = id,
                CreatedAtUtc = DateTime.UtcNow
            });

            _db.EntryTag.AddRange(tagLinks);
        }

        await _db.SaveChangesAsync();
        return true;
    }

    // Keep existing ModifyEntryAsync for backward compatibility
    public async Task<bool> ModifyEntryAsync(
        int entryId,
        string heading,
        string content,
        int? mainMoodId = null,
        int? secondaryMoodId = null,
        List<int>? extraMoodIds = null,
        List<int>? associatedTagIds = null)
    {
        return await ModifyUserEntryAsync(entryId, -1, heading, content, 
            mainMoodId, secondaryMoodId, extraMoodIds, associatedTagIds);
    }
    
    
    public async Task<bool> DeleteUserEntryAsync(int entryId, int userId)
    {
        var entry = await _db.Entry.FirstOrDefaultAsync(e => e.Id == entryId && e.UserId == userId);
        if (entry == null) return false;

        var moods = _db.EntryMood.Where(em => em.EntryId == entryId);
        var tags = _db.EntryTag.Where(et => et.EntryId == entryId);

        _db.EntryMood.RemoveRange(moods);
        _db.EntryTag.RemoveRange(tags);
        _db.Entry.Remove(entry);

        await _db.SaveChangesAsync();
        return true;
    }

}