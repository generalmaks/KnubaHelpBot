using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KnubaHelpBot.Models;

public class HelpFormFile
{
    [Key]
    public int Id { get; set; }
    public int HelpFormId { get; set; }

    [ForeignKey(nameof(HelpFormId))] public HelpForm? HelpForm { get; set; } = null;

    public byte[] FileData { get; set; } = null!;
    public string? FileType { get; set; }
}