using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using car_position_api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Shared;

namespace car_position_api.tests
{
	public class UnitTest1
	{
		[Fact]
		public async Task Test1Async()
		{
			Mock<EventHubProducerClient> mockProducer = new();
			EventHubProducerClient producer = mockProducer.Object;

			long batchSizeInBytes = 500;
			List<EventData> backingList = new();
			int batchCountThreshold = 3;

			EventDataBatch dataBatchMock = EventHubsModelFactory.EventDataBatch(
				batchSizeBytes: batchSizeInBytes,
				batchEventStore: backingList,
				batchOptions: new CreateBatchOptions(),
				eventData =>
				{
					int eventCount = backingList.Count;
					return eventCount < batchCountThreshold;
			});

			mockProducer.Setup(p => p.CreateBatchAsync(It.IsAny<CancellationToken>()))
					.ReturnsAsync(dataBatchMock);

			mockProducer.Setup(p => p.SendAsync(
			It.Is<EventDataBatch>(b => b == dataBatchMock),
			It.IsAny<CancellationToken>()))
			.Returns(Task.CompletedTask);

			var loggerMock = new Mock<ILogger<CarPositionController>>();
			var logger = loggerMock.Object;

			var carPosition = new CarPosition
			{
				CarId = 123,
				Latitude = 123.56,
				Longitude = 1.23
			};

			// Act
			var controller = new CarPositionController(logger, producer);
			var result = await controller.PostAsync(carPosition);
			
			//TODO Naredi druge teste za vsak assert, ker testiraš razliène stvari
			// Assert
			var okResult = Assert.IsType<OkObjectResult>(result);
			Assert.Contains("Car position saved", okResult.Value.ToString());

			mockProducer.Verify(p => p.SendAsync(It.IsAny<EventDataBatch>(), It.IsAny<CancellationToken>()), Times.Once);

			// Verify the batch contains the expected event data
			Assert.Single(backingList);
			Assert.Contains(backingList, e => e.EventBody.ToString().Contains("123"));
			
		}

	}
}