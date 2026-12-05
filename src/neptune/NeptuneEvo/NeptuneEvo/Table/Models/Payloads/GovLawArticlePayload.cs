namespace NeptuneEvo.Table.Models.Payloads;

public sealed class GovLawArticlePayload
{
	public int Id { get; set; }

	public string? Article { get; set; }

	public string? Description { get; set; }

	public int Fine { get; set; }
}
