using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BhoomiIQ;
public sealed class DesignFactory:IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args)=>new(new DbContextOptionsBuilder<AppDb>().UseNpgsql("Host=localhost;Database=bhoomiiq;Username=postgres;Password=design-only").Options);
}
