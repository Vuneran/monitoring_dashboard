using WebApplication1monitoring_dashboard.Models;
using Microsoft.EntityFrameworkCore;
using WebApplication1monitoring_dashboard.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=monitoring.db"));
builder.Services.AddHostedService<DataCollectorWorker>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();
using (var scope = app.Services.CreateScope()) //временый контейнер сервисов
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated(); //проверка на сущ файла бд
    if(!db.Sources.Any())
    {
        var source = new Source
        {
            Name = "Open Bitcoin",
            Url = "https://api.coingecko.com/api/v3/coins/bitcoin/market_chart?vs_currency=usd&days=1",
            IsActive = true
        };
        var metric = new Metric
        {
            Name = "Валюта",
            Unit = "USD",
            JsonPath = "prices",
            Source = source
        };
        var threshold = new Threshold
        {
            MinValue = 40000,
            MaxValue = 50000,
            IsEnabled = true,
            Metric = metric
        };
        db.Thresholds.Add(threshold);
        db.SaveChanges();
    }
    if (!db.Thresholds.Any())
    {
        var firstMetric = db.Metrics.First();
        db.Thresholds.Add(new Threshold
        {
            MinValue = -10,
            MaxValue = 30,
            IsEnabled = true,
            MetricId = firstMetric.Id
        });
        db.SaveChanges();
    }
    //var th = db.Thresholds.First();
    //th.MaxValue = 30;
    //db.SaveChanges();
}
app.MapControllers();
app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
