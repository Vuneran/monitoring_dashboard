using Microsoft.EntityFrameworkCore;
namespace WebApplication1monitoring_dashboard.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Source> Sources => Set<Source>();
        public DbSet<Metric> Metrics => Set<Metric>();
        public DbSet<Measurement> Measurements => Set<Measurement>();
        public DbSet<Threshold> Thresholds => Set<Threshold>();
    }
    public class Source
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public List<Metric> Metrics { get; set; } = new(); //связь один к многим
    }
    public class Metric
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public string JsonPath { get; set; } = string.Empty;
        public int SourceId { get; set; }
        public Source? Source { get; set; }
        public List<Measurement> Measurements { get; set; } = new();
        public Threshold? Threshold { get; set; }
    }
    public class Measurement
    {
        public int Id { get; set; }
        public double Value { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public int MetricId { get; set; }
        public Metric? Metric { get; set; }
    }
    public class Threshold
    {
        public int Id { get; set; }
        public double? MinValue { get; set; } //может быть null
        public double? MaxValue { get; set; }
        public bool IsEnabled { get; set; }
        public DateTime? LastAlertSent { get; set; }
        public int MetricId { get; set; }
        public Metric? Metric {  set; get; }
    }
}
