// TmsApi/Data/Configurations/StudentConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TmsApi.Domain.Entities;
namespace TmsApi.Infrastructure.Persistence.Configurations;


public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.RegistrationNumber).IsRequired().HasMaxLength(20);
        builder.Property<DateTime>("LastUpdated");

        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);

        builder.Property(s => s.GPA).HasColumnType("decimal(3, 2)");
        builder.Property(s => s.Version).IsRowVersion();

        builder.Property(s => s.IsActive).IsRequired();

        builder.HasIndex(s => s.RegistrationNumber).IsUnique(); 

        builder.HasQueryFilter(s => !s.IsDeleted);
        // Make RegistrationNumber unique.

        // Relationships:

        // Student (One) to Enrollment (Many)
        // If a Student is deleted, prevent deletion if there are associated Enrollments.
        builder
            .HasMany(s => s.Enrollments)
            .WithOne(e => e.Student)
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        
        builder
            .HasMany(s => s.Certificates)
            .WithOne(c => c.Student)
            .HasForeignKey(c => c.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}