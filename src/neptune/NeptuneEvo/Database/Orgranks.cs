using System;
using LinqToDB.Mapping;

namespace Database;

[Table("orgranks")]
public class Orgranks
{
	[Column("uuid")]
	[NotNull]
	public int Uuid { get; set; }

	[Column("name")]
	[NotNull]
	public string Name { get; set; }

	[Column("id")]
	[NotNull]
	public int Id { get; set; }

	[Column("rank")]
	[Nullable]
	public int? Rank { get; set; }

	[Column("date")]
	[Nullable]
	public DateTime? Date { get; set; }

	[Column("avatar")]
	[Nullable]
	public string Avatar { get; set; }

	[Column("access")]
	[Nullable]
	public string Access { get; set; }

	[Column("lock")]
	[Nullable]
	public string Lock { get; set; }

	[Column("lastLoginDate")]
	[Nullable]
	public DateTime? LastLoginDate { get; set; }

	[Column("time")]
	[Nullable]
	public string Time { get; set; }

	[Column("tasks")]
	[Nullable]
	public string Tasks { get; set; }

	[Column("warns")]
	[NotNull]
	public sbyte Warns { get; set; }

	[Column("invited_by")]
	[Nullable]
	public string InvitedBy { get; set; }

	[Column("department_id")]
	[NotNull]
	public int DepartmentId { get; set; }

	[Column("department_rank")]
	[NotNull]
	public int DepartmentRank { get; set; }
}
