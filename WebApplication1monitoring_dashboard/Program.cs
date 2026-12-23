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
    //db.Database.EnsureDeleted(); //удалить бд
    db.Database.EnsureCreated(); //проверка на сущ файла бд
    if(!db.Sources.Any())
    {
        var source = new Source
        {
            Name = "Open Crypto",
            Url = "https://api.coingecko.com/api/v3/simple/price?ids=bitcoin,ethereum,solana&vs_currencies=usd",
            IsActive = true
        };
        var btc = new Metric { Name = "Bitcoin", Unit = "USD", JsonPath = "bitcoin", Source = source };
        var eth = new Metric { Name = "Ethereum", Unit = "USD", JsonPath = "ethereum", Source = source };
        var sol = new Metric { Name = "Solana", Unit = "USD", JsonPath = "solana", Source = source };
        db.Thresholds.AddRange(
            new Threshold { MinValue = 40000, MaxValue = 50000, IsEnabled = true, Metric = btc },
            new Threshold { MinValue = 1000, MaxValue = 2500, IsEnabled = true, Metric = eth },
            new Threshold { MinValue = 40, MaxValue = 100, IsEnabled = true, Metric = sol }
            );
        db.SaveChanges();
    }
    if(!db.Sources.Any(s => s.Name == "Open-Meteo Москва"))
    {
        var weathersource = new Source
        {
            Name = "Open-Meteo Москва",
            Url = "https://api.open-meteo.com/v1/forecast?latitude=55.752&longitude=37.6178&current=temperature_2m",
            IsActive = true
        };
        var tempMetric = new Metric
        {
            Name = "температура",
            Unit = "C",
            JsonPath = "temperature_2m",
            Source = weathersource,
            Threshold = new Threshold
            {
                MinValue = -25, MaxValue = 30, IsEnabled = true,
            }
        };
        db.Metrics.Add(tempMetric);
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
}
app.MapControllers();
app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
