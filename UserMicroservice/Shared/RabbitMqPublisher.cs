using RabbitMQ.Client;
using Newtonsoft.Json;
using System.Text;
using System.Threading.Tasks;
using UserMicroservice.Models;

public class RabbitMqPublisher
{
    private readonly ConnectionFactory _factory;

    public RabbitMqPublisher()
    {
        _factory = new ConnectionFactory()
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest"
        };
    }

    public async Task PublishUserRegistered(UserRegisteredEvent user)
    {
        try
        {
            using var connection = await _factory.CreateConnectionAsync();
            using var channel = await connection.CreateChannelAsync(); 

            await channel.QueueDeclareAsync(queue: "user-registered-queue",
                                          durable: false,
                                          exclusive: false,
                                          autoDelete: false,
                                          arguments: null);

            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(user));

            await channel.BasicPublishAsync(exchange: "",
                                          routingKey: "user-registered-queue",
                                          body: body,
                                          mandatory: false);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error publishing message: {ex.Message}");
            throw;
        }
    }
}

