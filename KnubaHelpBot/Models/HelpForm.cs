using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace KnubaHelpBot.Models;

public class HelpForm
{
    [Key]
    public int Id { get; init; }
    public long TelegramId { get; set; }
    public string? FullName { get; private set; }
    public string? Group { get; private set; }
    public string? TelegramTag { get; set; }
    public string? Wishes { get; set; }
    public int Step { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    
    public List<HelpFormFile> Files { get; set; } = [];

    public string? SetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Ви ввели пусте Імя";
        
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 3)
            return "Ви повинні ввести повне Імя, \"Прізвище Імя По-Батькові.\n";
        
        var regex = new Regex(@"^[А-ЯҐЄІЇ][а-яґєії]+$");

        if (parts.Any(part => !regex.IsMatch(part)))
        {
            return
                "Ваше Прізвище, Імя або По-батькові починались не з великої літери, " +
                "або були написані не українською Кирилицею.";
        }

        FullName = name.Trim();
        return null;
    }
    
    public string? SetGroup(string? group)
    {
        if (string.IsNullOrWhiteSpace(group))
            return "Ви ввели пусту групу.";

        group = group.Trim().ToUpper();
        
        Group = group;
        return null;
    }
}