using NeptuneEvo.Handles;
using NeptuneEvo.Table.Board;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Fractions.Table.Board;

public class Repository
{
	public static void Get(ExtPlayer player, int index)
	{
		NeptuneEvo.Table.Board.Repository.Get(player, TableSideKind.Fraction, index);
	}

	public static bool Add(ExtPlayer player, string title, string text)
	{
		return NeptuneEvo.Table.Board.Repository.Add(player, TableSideKind.Fraction, title, text);
	}

	public static void Update(ExtPlayer player, int index, string title, string text)
	{
		NeptuneEvo.Table.Board.Repository.Update(player, TableSideKind.Fraction, index, title, text);
	}

	public static void Delete(ExtPlayer player, int index)
	{
		NeptuneEvo.Table.Board.Repository.Delete(player, TableSideKind.Fraction, index);
	}
}
