namespace Shared
{
	public class CarPosition
	{
		public int CarId { get; set; }
		public double Longitude { get; set; }
		public double Latitude { get; set; }

		public override string ToString()
		{
			return $"{{id:{CarId}, Longitude:{Longitude}, Latitude:{Latitude}}}";
		}
	}
}
