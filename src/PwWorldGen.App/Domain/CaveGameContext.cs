using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using PwWorldGen.App.Domain.Models;

namespace PwWorldGen.App.Domain;

public class CaveGameContext : DbContext
{
    public DbSet<CaveGameProfile> Profiles { get; set; }
    
    public CaveGameContext(DbContextOptions<CaveGameContext> options) : base(options)
    {
        
    }
}