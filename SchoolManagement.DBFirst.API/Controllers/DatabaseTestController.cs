
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagement.DBFirst.API.Data;

namespace SchoolManagement.DBFirst.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class DatabaseTestController : ControllerBase
    {
        private readonly SchoolManagementContext _context;

        public DatabaseTestController(
            SchoolManagementContext context)
        {
            _context = context;
        }

        [HttpGet("connection")]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                bool isConnected =
                    await _context.Database.CanConnectAsync();

                if (isConnected)
                {
                    return Ok(new
                    {
                        status = "Success",
                        message = "Database connection is healthy."
                    });
                }

                return StatusCode(503, new
                {
                    status = "Failed",
                    message = "Database connection is unavailable."
                });
            }
            catch (Exception)
            {
                return StatusCode(503, new
                {
                    status = "Failed",
                    message = "Unable to verify database connectivity."
                });
            }
        }
    }
}
