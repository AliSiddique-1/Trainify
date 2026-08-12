using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RailwaysProject.Data;

namespace RailwaysProject.Controllers
{
    [ApiController]
    [Route("api")]
    public class ApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("trains")]
        public async Task<IActionResult> GetTrains()
        {
            try
            {
                var trains = await _context.Trains
                    .Select(t => new
                    {
                        t.TrainId,
                        t.TrainName,
                        t.TrainNo,
                        t.RouteFrom,
                        t.RouteTo,
                        t.DepartureTime,
                        t.NoOfCompartments
                    })
                    .ToListAsync();

                return Ok(trains);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
