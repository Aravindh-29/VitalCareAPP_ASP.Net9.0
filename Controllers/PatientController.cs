using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitalCare.PatientService.Data;
using VitalCare.PatientService.Models;

namespace VitalCare.PatientService.Controllers
{
    public class PatientController : Controller
    {
        private readonly AppDbContext _context;
        private static readonly Random _random = new();

        public PatientController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Add(Patient model)
        {
            model.Systolic = _random.Next(90, 181);
            model.Diastolic = _random.Next(60, 121);
            model.Status = GetStatus(model.Systolic);
            model.CreatedDate = DateTime.UtcNow;

            _context.Patients.Add(model);
            await _context.SaveChangesAsync();

            TempData["Result"] =
                $"{model.Name} | BP: {model.Systolic}/{model.Diastolic} | {model.Status}";
            TempData["Generated"] = true;

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> List()
        {
            var patients = await _context.Patients
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return View(patients);
        }

        [HttpPost]
public async Task<IActionResult> Delete(int id)
{
    var patient = await _context.Patients.FindAsync(id);

    if (patient != null)
    {
        _context.Patients.Remove(patient);
        await _context.SaveChangesAsync();
    }

    return RedirectToAction("List");
}

        private string GetStatus(int systolic)
        {
            if (systolic < 90) return "Low BP";
            if (systolic <= 140) return "Normal BP";
            return "High BP";
        }
    }
}