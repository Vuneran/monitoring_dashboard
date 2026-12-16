using Microsoft.EntityFrameworkCore;
using WebApplication1monitoring_dashboard.Models;
using Microsoft.AspNetCore.Mvc;
namespace WebApplication1monitoring_dashboard.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MeasurementsController : ControllerBase
{
    private readonly AppDbContext _db;
    public MeasurementsController(AppDbContext db)
    {
        _db = db;
    }
    [HttpGet]
    public async Task<IActionResult> GetMeasurements()
    {
        var data = await _db.Measurements.OrderByDescending(m => m.Timestamp).Take(30).OrderBy(m => m.Timestamp).Select(m => new { time = m.Timestamp.ToString("HH:mm:ss"), value = m.Value }).ToListAsync();
        return Ok(data);
    }
}
