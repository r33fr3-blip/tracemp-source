using LinqToDB.Mapping;

namespace Database;

[Table("items_data")]
public class ItemsData
{
	[Column("auto_id")]
	[PrimaryKey]
	[Identity]
	public int AutoId { get; set; }

	[Column("data_id")]
	[Nullable]
	public string DataId { get; set; }

	[Column("item_id")]
	[Nullable]
	public short? ItemId { get; set; }

	[Column("item_count")]
	[Nullable]
	public int? ItemCount { get; set; }

	[Column("item_data")]
	[Nullable]
	public string ItemData { get; set; }

	[Column("location")]
	[Nullable]
	public string Location { get; set; }

	[Column("slotId")]
	[Nullable]
	public short? SlotId { get; set; }

	[Column("row_version")]
	[NotNull]
	public ulong RowVersion { get; set; }
}
