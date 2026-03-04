using System.ComponentModel.DataAnnotations;

namespace VitalCare.PatientService.Models
{
    public class Patient
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public int Age { get; set; }

        public string Sex { get; set; } = string.Empty;

        public int Systolic { get; set; }

        public int Diastolic { get; set; }

        public string Status { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    }
}