using KnubaHelpBot.Models;
using Microsoft.EntityFrameworkCore;

namespace KnubaHelpBot;

public class BotDbContext : DbContext
{
    public DbSet<HelpForm> HelpForms { get; set; }
    public DbSet<HelpFormFile> HelpFormFiles { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var path = @"/app/Database/database.db";
        optionsBuilder.UseSqlite("Data Source=" + path);
    }
}