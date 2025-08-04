using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using UserMicroservice.Models;

namespace UserMicroservice.Controllers
{
    [Route("api/user/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {

        private readonly RabbitMqPublisher _publisher;

        public UserController(RabbitMqPublisher publisher)
        {
            _publisher = publisher;
        }

        [HttpGet]
        public string index()
        {
            return "All Users";
        }

        [HttpPost("register")]
        public async Task<IActionResult> RegisterUser([FromBody] UserRegisteredEvent newUser)
        {
            
              await  _publisher.PublishUserRegistered(newUser);

            return Ok(new { message = "User registered and event published." });
        }
    }

    
}
