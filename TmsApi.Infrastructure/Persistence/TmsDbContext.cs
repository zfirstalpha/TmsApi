using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
namespace TmsApi.Infrastructure.Persistence;

  public class TmsDbContext : IdentityDbContext<TmsUser>
  {
  public TmsDbContext(DbContextOptions<TmsDbContext> options) : base(options){}

    public DbSet<Student> Students => Set<Student>();
  public DbSet<Course> Courses => Set<Course>();
  public DbSet<Enrollment> Enrollments => Set<Enrollment>();
  public DbSet<Assessment> Assessments => Set<Assessment>();
  public DbSet<Certificate> Certificates => Set<Certificate>();
  public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    // This line tells EF Core to find and apply all configurations
    // that implement IEntityTypeConfiguration in the same assembly as TmsDbContext.
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(TmsDbContext).Assembly);

    // Call the base method
    base.OnModelCreating(modelBuilder);
  }
}