using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


public class EntryTag
{
    [Key]
    public int Id { get; set; }
        
    public int EntryId { get; set; }
        
    [ForeignKey("EntryId")]
    public Entry? Entry { get; set; }
        
    public int TagId { get; set; }
        
    [ForeignKey("TagId")]
    public Tag? Tag { get; set; }
        
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}