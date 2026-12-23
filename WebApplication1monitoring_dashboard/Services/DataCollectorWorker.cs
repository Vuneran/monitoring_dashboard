using Microsoft.Extensions.Hosting;
using WebApplication1monitoring_dashboard.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
namespace WebApplication1monitoring_dashboard.Services
{
    public class DataCollectorWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DataCollectorWorker> _logger;
        private readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        public DataCollectorWorker(IServiceScopeFactory scopeFactory, ILogger<DataCollectorWorker> logger) { _scopeFactory = scopeFactory; _logger = logger; _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0"); }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await CollectDataAsync(stoppingToken);
            }
        }
        private async Task<string?> FetchJsonWithRetryAsync(string url, string metricName, CancellationToken ct)
        {
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    return await _httpClient.GetStringAsync(url, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Попытка {attempt}/3 для {metricName} не удалась: {ex.Message}");
                    if (attempt == 3)
                    {
                        string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Критический сбой ({metricName}) по адресу {url}: {ex.Message}\n";
                        await File.AppendAllTextAsync("error.log", logLine, ct);
                        _logger.LogError($"Все 3 попытки закончились, ошибка записана в лог error.log");
                    }
                    else
                    {
                        await Task.Delay(2000, ct);
                    }
                }
            }
            return null;
        }
        private async Task CollectDataAsync(CancellationToken stoppingToken)
        {
            //Открыть сеанс бд
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var metrics = await db.Metrics.Include(m => m.Source).Include(m => m.Threshold).Where(m => m.Source != null && m.Source.IsActive).ToListAsync(stoppingToken);

            foreach (var metric in metrics)
            {
                try
                {
                    //скач текст ответа
                    var json = await FetchJsonWithRetryAsync(metric.Source!.Url, metric.Name, stoppingToken);
                    if (json == null)
                        continue;
                    //вытащить число из json
                    using var doc = JsonDocument.Parse(json);
                    double value;
                    if(metric.JsonPath == "temperature_2m")
                    {
                        value = doc.RootElement.GetProperty("current").GetProperty("temperature_2m").GetDouble();
                    }
                    else
                    {
                        value = doc.RootElement.GetProperty(metric.JsonPath).GetProperty("usd").GetDouble();
                    }
                    var measurement = new Measurement
                    {
                        Value = value,
                        Timestamp = DateTime.Now,
                        MetricId = metric.Id
                    };
                    db.Measurements.Add(measurement);
                    _logger.LogInformation($"Собрано {metric.Name}: {value} {metric.Unit}");
                    if (metric.Threshold != null && metric.Threshold.IsEnabled)
                    {
                        bool isTooLow = metric.Threshold.MinValue.HasValue && value < metric.Threshold.MinValue.Value;
                        bool isTooHigh = metric.Threshold.MaxValue.HasValue && value > metric.Threshold.MaxValue.Value;
                        if (isTooLow || isTooHigh)
                        {
                            try
                            {
                                using var smtp = new SmtpClient("127.0.0.1", 25);
                                var mail = new MailMessage(
                                    from: "monitor@localhost.ru",
                                    to: "admin@localhost.ru",
                                    subject: $"Тревога: {metric.Name}",
                                    body: $"Показатель «{metric.Name}» вышел за пределы нормы!\n" +
                                          $"Текущее значение: {Math.Round(value, 2)} {metric.Unit}\n" +
                                          $"Допустимый диапазон: от {metric.Threshold.MinValue} до {metric.Threshold.MaxValue}\n" +
                                          $"Время фиксации: {DateTime.Now}"
                                );

                                await smtp.SendMailAsync(mail, stoppingToken);
                                metric.Threshold.LastAlertSent = DateTime.Now;
                                _logger.LogWarning("УСПЕХ: Отправлено Email-уведомление!");
                            }
                            catch (Exception mailEx)
                            {
                                _logger.LogError($"Ошибка отправки Email: {mailEx.Message}");
                            }
                        }
                    }

                }
                catch (Exception ex)
                {
                    _logger.LogError($"Ошибка сбора: {ex.Message}");
                }
            }
            await db.SaveChangesAsync(stoppingToken);
        }
    }
}