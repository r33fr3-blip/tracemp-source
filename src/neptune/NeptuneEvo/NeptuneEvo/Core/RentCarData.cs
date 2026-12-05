using System.Collections.Generic;
using NeptuneEvo.Jobs.Models;
using Newtonsoft.Json;

namespace NeptuneEvo.Core;

public class RentCarData
{
	public int Id { get; set; }

	public string Model { get; set; }

	public int Price { get; set; }

	[JsonIgnore]
	public List<RentCarId> CarsId { get; set; }

	[JsonIgnore]
	public JobsId Job { get; set; }

	public RentCarData(int Id, string Model, int Price, List<RentCarId> CarsId, JobsId Job = JobsId.None)
	{
		this.Id = Id;
		this.Model = Model;
		this.Price = Price;
		this.CarsId = CarsId;
		this.Job = Job;
	}
}
