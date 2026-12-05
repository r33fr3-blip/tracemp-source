namespace NeptuneEvo.Table.Models.Payloads;

public sealed class StoreLogFilterPayload
{
	public string? Author { get; set; }

	public string? Action { get; set; }

	public string? Date { get; set; }

	public string? Query { get; set; }

	public string? Type { get; set; }

	public int PageNumber { get; set; } = 1;

	public int PageSize { get; set; } = 50;

	public string? Sort { get; set; }

	public int Page { get; set; }
}
