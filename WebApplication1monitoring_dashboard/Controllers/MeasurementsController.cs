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
    public class ThresholdDto //вспомогательный класс для объекта переноса данных
    {
        public double? Max { get; set; }
        public double? Min { get; set; }
        public bool Enabled { get; set; }
    }
    [HttpGet("threshold")]
    public async Task<IActionResult> GetThresholds()
    {
        var th = await _db.Thresholds.FirstOrDefaultAsync(); //достать первую настройку порогов с бд
        if (th == null)
            return NotFound();
        return Ok(new {min = th.MinValue, max = th.MaxValue, enabled = th.IsEnabled}); //отдать json 
    }
    [HttpPost("threshold")]
    public async Task<IActionResult> UpdateThreshold([FromBody] ThresholdDto dto)
    {
        var th = await _db.Thresholds.FirstOrDefaultAsync();
        if (th == null)
            return NotFound();
        th.MinValue = dto.Min; // перезаписывать старые значения
        th.MaxValue = dto.Max;
        th.IsEnabled = dto.Enabled;
        await _db.SaveChangesAsync();
        return Ok();
    }
}
