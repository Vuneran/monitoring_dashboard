using Microsoft.EntityFrameworkCore;
using WebApplication1monitoring_dashboard.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net.WebSockets;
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
    [HttpGet("sources")]
    public async Task<IActionResult> GetSources()
    {
        var sources = await _db.Sources.Select(s => new { id = s.Id, name = s.Name }).ToListAsync();
        return Ok(sources);
    }
    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics([FromQuery] int? sourceId)
    {
        var query = _db.Metrics.Include(m => m.Source).AsQueryable();
        if (sourceId.HasValue)
            query = query.Where(mbox => mbox.SourceId == sourceId.Value);
        var metrics = await query.Select(m => new { id = m.Id, sourceId = m.SourceId, name = $"{m.Name} ({m.Unit})"}).ToListAsync();
        return Ok(metrics);
    }
    [HttpGet]
    public async Task<IActionResult> GetMeasurements([FromQuery] int? sourceId, [FromQuery] int? metricId, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var metricsQuery = _db.Metrics.AsQueryable();
        if (sourceId.HasValue)
        {
            metricsQuery = metricsQuery.Where(m => m.SourceId == sourceId.Value);
        }
        var activeMetrics = await metricsQuery.ToListAsync();
        int targetMetricId = metricId ?? activeMetrics.FirstOrDefault()?.Id ?? 1;
        var baseQuery = _db.Measurements.Include(m => m.Metric).AsQueryable();
        if (sourceId.HasValue)
            baseQuery = baseQuery.Where(m => m.Metric!.SourceId == sourceId.Value);
        if(from.HasValue)
        {
            baseQuery = baseQuery.Where(m => m.Timestamp >= from.Value);
        }
        if (to.HasValue)
            baseQuery = baseQuery.Where(m => m.Timestamp <= to.Value);
        var selectedDate = await baseQuery.Where(m=>m.MetricId == targetMetricId).OrderByDescending(m=> m.Timestamp).Take(50).OrderBy(m => m.Timestamp).ToListAsync();
        double avg = selectedDate.Any() ? Math.Round(selectedDate.Average(x => x.Value), 2) : 0;
        double min = selectedDate.Any() ? Math.Round(selectedDate.Min(x => x.Value), 2) : 0;
        double max = selectedDate.Any() ? Math.Round(selectedDate.Max(x => x.Value), 2) : 0;
        string trend = "Стабильно ->";
        if (selectedDate.Count >= 2)
        {
            double diff = Math.Round(selectedDate.Last().Value - selectedDate.First().Value, 2);
            if (diff > 0)
                trend = $"Рост ^ (+{diff})";
            else if (diff < 0)
                trend = $"Падение v ({diff})";
        }
        var series = new List<object>();
        foreach (var m in activeMetrics)
        {
            var points = await baseQuery.Where(x => x.MetricId == m.Id).OrderByDescending(x => x.Timestamp).Take(30).OrderBy(x => x.Timestamp).Select(x => new { time = x.Timestamp.ToString("HH:mm:ss"), value = Math.Round(x.Value, 2) }).ToListAsync();
            series.Add(new { metricId = m.Id, name = m.Name, unit = m.Unit, points });
        }
        return Ok(new {stats = new { avg, min, max, trend}, series});
    }
    public class ThresholdDto //вспомогательный класс для объекта переноса данных
    {
        public int MetricId { get; set; }
        public double? Max { get; set; }
        public double? Min { get; set; }
        public bool Enabled { get; set; }
    }
    [HttpGet("threshold")]
    public async Task<IActionResult> GetThresholds([FromQuery] int? metricId)
    {
        var th = metricId.HasValue ? await _db.Thresholds.FirstOrDefaultAsync(t => t.MetricId == metricId.Value) : await _db.Thresholds.FirstOrDefaultAsync(); //достать первую настройку порогов с бд

        if (th == null)
            return NotFound();
        return Ok(new {min = th.MinValue, max = th.MaxValue, enabled = th.IsEnabled}); //отдать json 
    }
    [HttpPost("threshold")]
    public async Task<IActionResult> UpdateThreshold([FromBody] ThresholdDto dto)
    {
        var th = await _db.Thresholds.FirstOrDefaultAsync(t => t.MetricId == dto.MetricId);
        if (th == null)
            return NotFound();
        th.MinValue = dto.Min; // перезаписывать старые значения
        th.MaxValue = dto.Max;
        th.IsEnabled = dto.Enabled;
        await _db.SaveChangesAsync();
        return Ok();
    }
    [HttpGet("error")]
    public async Task<IActionResult> GetErrorLog()
    {
        if (!System.IO.File.Exists("error.log"))
            return Ok(new { log = "Ошибок не найдено. Все API работают." });
        var text = await System.IO.File.ReadAllTextAsync("error.log");
        return Ok(new { log = text });
    }
}
