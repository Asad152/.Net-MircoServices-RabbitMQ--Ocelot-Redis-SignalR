using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class UserRegisteredConsumer : BackgroundService
{
    private readonly ILogger<UserRegisteredConsumer> _logger;
    private readonly IConfiguration _configuration;
    private IConnection _connection;
    private IChannel _channel;
    private readonly bool _isRabbitMqEnabled;
    private readonly RabbitMqSettings _rabbitMqSettings;

    public UserRegisteredConsumer(
        ILogger<UserRegisteredConsumer> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;

        // Read configuration
        _isRabbitMqEnabled = _configuration.GetValue<bool>("RabbitMQ:Enabled", false);
        _rabbitMqSettings = _configuration.GetSection("RabbitMQ").Get<RabbitMqSettings>() ?? new RabbitMqSettings();
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_isRabbitMqEnabled)
        {
            _logger.LogInformation("RabbitMQ consumer is disabled in configuration. Skipping startup.");
            return;
        }

        _logger.LogInformation("Starting RabbitMQ UserRegisteredConsumer...");
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_isRabbitMqEnabled)
        {
            _logger.LogInformation("RabbitMQ is disabled. Consumer will not process messages.");

            // Keep the service running but do nothing
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(10000, stoppingToken);
            }
            return;
        }

        await ConnectAndConsumeAsync(stoppingToken);
    }

    private async Task ConnectAndConsumeAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory()
        {
            HostName = _rabbitMqSettings.HostName,
            UserName = _rabbitMqSettings.UserName,
            Password = _rabbitMqSettings.Password,
            Port = _rabbitMqSettings.Port,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Attempting to connect to RabbitMQ at {HostName}:{Port}",
                    _rabbitMqSettings.HostName, _rabbitMqSettings.Port);

                _connection = await factory.CreateConnectionAsync();
                _channel = await _connection.CreateChannelAsync();

                await _channel.QueueDeclareAsync(queue: "user-registered-queue",
                                               durable: false,
                                               exclusive: false,
                                               autoDelete: false,
                                               arguments: null);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += async (model, ea) =>
                {
                    try
                    {
                        var body = ea.Body.ToArray();
                        var json = Encoding.UTF8.GetString(body);
                        var user = JsonConvert.DeserializeObject<UserRegisteredEvent>(json);

                        _logger.LogInformation("✅ Received new user: {FullName}", user?.FullName);
                        await ProcessUserRegistrationAsync(user);
                        _logger.LogInformation("📦 Processed user: {FullName}", user?.FullName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message");
                    }
                };

                await _channel.BasicConsumeAsync(queue: "user-registered-queue",
                                               autoAck: true,
                                               consumer: consumer);

                _logger.LogInformation("✅ Connected to RabbitMQ and started consuming messages");

                // Keep consuming until cancelled or connection fails
                while (!stoppingToken.IsCancellationRequested && _connection.IsOpen)
                {
                    await Task.Delay(1000, stoppingToken);
                }

                if (!_connection.IsOpen)
                {
                    _logger.LogWarning("RabbitMQ connection closed. Will attempt to reconnect...");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RabbitMQ connection failed. Retrying in 10 seconds...");

                try
                {
                    _channel?.Dispose();
                    _connection?.Dispose();
                }
                catch { }

                if (!stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(10000, stoppingToken); // Wait 10 seconds before retry
                }
            }
        }
    }

    private async Task ProcessUserRegistrationAsync(UserRegisteredEvent user)
    {
        await Task.Delay(100); // Simulate processing
        // Add your business logic here
    }

    public override void Dispose()
    {
        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error disposing RabbitMQ resources");
        }
        finally
        {
            base.Dispose();
        }
    }
}

public class RabbitMqSettings
{
    public string HostName { get; set; } = "localhost";
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public int Port { get; set; } = 5672;
}

public class UserRegisteredEvent
{
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? FullName { get; set; }
}