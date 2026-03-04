using Microsoft.EntityFrameworkCore;
using VitalCare.PatientService.Models;

namespace VitalCare.PatientService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Patient> Patients => Set<Patient>();
    }
}