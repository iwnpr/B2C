using Asp.Versioning;
using System.Threading.Tasks;
using Domain.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace B2C.API.V1.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Produces("application/json")]
    [Route("v1/[controller]")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class TestController : Controller
    {
        private IOrderAsyncSaver OrderAsyncSaver { get; }

        public TestController(IOrderAsyncSaver orderAsyncSaver)
        {
            OrderAsyncSaver = orderAsyncSaver;
        }

        /// <summary>
        /// Получение названия текущего окружения
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Test()
        {
            return Ok();
        }
    }
}