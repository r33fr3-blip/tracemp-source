using System.Collections.Generic;
using NeptuneEvo.Core;

namespace NeptuneEvo.Players.Models;

public class CreatorData
{
	public bool Inside { get; set; }

	public bool Changed { get; set; }

	public bool IsCreate { get; set; } = true;

	public bool PaidChange { get; set; }

	public bool Completing { get; set; }

	public string OperationId { get; set; } = "";

	public Dictionary<int, List<Tattoo>> Tattoos { get; set; } = new Dictionary<int, List<Tattoo>>();
}
