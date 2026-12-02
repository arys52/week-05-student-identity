using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentDirectory.Data;
using StudentDirectory.Models;

namespace StudentDirectory.Controllers;

[Authorize]
public sealed class StudentsController(AppDbContext db, ILogger<StudentsController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var students = await db.Students.AsNoTracking().OrderBy(student => student.Id).ToListAsync();
        return View(students);
    }

    public async Task<IActionResult> Details(int id)
    {
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(student => student.Id == id);
        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public IActionResult Create() => View("Form", new StudentForm());

    [Authorize(Roles = "Admin"), HttpPost]
    public Task<IActionResult> Create(StudentForm form, CancellationToken cancellationToken)
    {
        form.Id = 0;
        return SaveAsync(form, new Student(), isNew: true, cancellationToken);
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await db.Students.FindAsync(id);
        return student is null ? NotFound() : View("Form", new StudentForm
        {
            Id = student.Id, FirstName = student.FirstName, LastName = student.LastName,
            Specialty = student.Specialty, Version = student.Version
        });
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public async Task<IActionResult> Edit(int id, StudentForm form, CancellationToken cancellationToken)
    {
        if (id != form.Id)
            return BadRequest();

        var student = await db.Students.FindAsync(id);
        return student is null ? NotFound() : await SaveAsync(form, student, isNew: false, cancellationToken);
    }

    private async Task<IActionResult> SaveAsync(StudentForm form, Student student, bool isNew, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View("Form", form);

        student.FirstName = form.FirstName.Trim();
        student.LastName = form.LastName.Trim();
        student.Specialty = form.Specialty.Trim();
        if (isNew)
            db.Students.Add(student);
        else
        {
            db.Entry(student).Property(row => row.Version).OriginalValue = form.Version;
            student.Version = Guid.NewGuid();
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning("Student {Id} edit was rejected because its version changed.", student.Id);
            return Conflict("Жазба өзгертілген. Профильді қайта ашып, өзгерістерді енгізіңіз.");
        }


        TempData["Message"] = isNew ? "Студент қосылды." : "Өзгерістер сақталды.";
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await db.Students.FindAsync(id);
        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin"), HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, Guid version)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null)
            return NotFound();

        db.Entry(student).Property(row => row.Version).OriginalValue = version;
        db.Students.Remove(student);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning("Student {Id} deletion was rejected because its version changed.", id);
            return Conflict("Жазба өзгертілген. Профильді қайта ашып, жоюды растаңыз.");
        }

        TempData["Message"] = "Студент жазбасы жойылды.";
        return RedirectToAction(nameof(Index));
    }
}
