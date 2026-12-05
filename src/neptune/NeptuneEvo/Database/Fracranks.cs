using System;
using LinqToDB.Mapping;

namespace Database;

[Table("fracranks")]
public class Fracranks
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
	[NotNull]
	public int Rank { get; set; }

	[Column("date")]
	[NotNull]
	public DateTime Date { get; set; }

	[Column("avatar")]
	[NotNull]
	public string Avatar { get; set; }

	[Column("access")]
	[NotNull]
	public string Access { get; set; }

	[Column("lock")]
	[NotNull]
	public string Lock { get; set; }

	[Column("lastLoginDate")]
	[NotNull]
	public DateTime LastLoginDate { get; set; }

	[Column("time")]
	[NotNull]
	public string Time { get; set; }

	[Column("tasks")]
	[NotNull]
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
