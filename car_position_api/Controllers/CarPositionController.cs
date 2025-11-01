using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Amqp.Framing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shared;
using Shared.Models;
using System.Collections.ObjectModel;
using System.Diagnostics.Tracing;
using System.Text;

namespace car_position_api.Controllers
{
    [ApiController]
    [Route("/api/[controller]")]
    public class CarPositionController : ControllerBase
    {
        private readonly ILogger<CarPositionController> _logger;
		private readonly Dictionary<string, Hub> _eventHubProducers;
		private readonly IDbContextFactory<PostgresContext> _dbContextFactory;
		private readonly Dictionary<int, string> _regionLookup;
		public CarPositionController(
			ILogger<CarPositionController> logger, 
			IDbContextFactory<PostgresContext> dbContextFactory, 
			Dictionary<string, Hub> eventHubProducers,
			Dictionary<int, string> regionLookup)
        {
            _logger = logger;
			_eventHubProducers = eventHubProducers;
			_dbContextFactory = dbContextFactory;
			_regionLookup = regionLookup;
		}

		[HttpPost]
		public async Task<IActionResult> PostAsync([FromBody] CarPosition data)
        {
			int carId = data.CarId;
			double carLongitude = data.Longitude;
			double carLatitude = data.Latitude;

			string? region;
			using (var dbContext = _dbContextFactory.CreateDbContext())
			{
				region = (from r in dbContext.Registration
						  join rl in dbContext.LookupRegistration on r.Region equals rl.Id
						  where r.Id == carId
						  select rl.Region)
				 .FirstOrDefault();


				if (region == null)
				{
					return Unauthorized(new { message = "The car is unregistered", data });
				}
			}
		
			try
            {
				DateTime nowUtc = DateTime.UtcNow;
				string eventData = System.Text.Json.JsonSerializer.Serialize(new {
					Time = nowUtc.ToString("yyyy-MM-dd'T'HH:mm:sszzz"),
					CarId = carId,
					Longitude = carLongitude,
					Latitude = carLatitude
                });

				// Select queue
				EventHubProducerClient? producer = null;
				foreach (KeyValuePair<string, Hub> entry in _eventHubProducers)
				{
					if(!string.Equals(entry.Key.ToUpper(), region.ToUpper())){
						producer = entry.Value.Producer;
						break;
					}
				}

				if(producer == null)
				{
					producer = _eventHubProducers["OTHER"].Producer;
				}

				using EventDataBatch batch = await producer.CreateBatchAsync();
				batch.TryAdd(new EventData(Encoding.UTF8.GetBytes(eventData)));
				await producer.SendAsync(batch);

				_logger.LogInformation("Posted car position data");
			} catch
            {
				return StatusCode(500);
			}

			return Ok(new { message = "Car position saved!", data});
		}
    }
}
