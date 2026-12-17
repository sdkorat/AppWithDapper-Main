using AppWithDapper.Services;
using BackendApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OpenAI;
using System.Text.Json;

namespace BackendApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatBotController : ControllerBase
    {
        private readonly ChatBotService _chatbotService;

        public ChatBotController()
        {
            _chatbotService = new ChatBotService();
        }

        [HttpPost("GetResponse")]
        public async Task<IActionResult> GetResponse([FromBody] ChatRequest message)
        {
            var response = await ChatBotService.GetModelResponse(message);
            return Ok(new { response });
        }

    }
}
