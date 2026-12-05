using System;
using System.Collections.Generic;
using System.Linq;
using NeptuneEvo.Fractions.Models;
using NeptuneEvo.Table.Models;

namespace NeptuneEvo.Table.Modules;

public static class NewsHelper
{
	public static List<object> GetFractionRows(FractionData? fractionData, int memberUuid, bool canEditAll)
	{
		return BuildBoardRows(fractionData?.BoardsList, memberUuid, canEditAll);
	}

	public static List<object> BuildBoardRows(List<BoardData>? boardsList, int memberUuid = 0, bool canEditAll = false)
	{
		List<object> list = new List<object>();
		if (boardsList == null || boardsList.Count == 0)
		{
			return list;
		}
		List<BoardData> list2 = boardsList.ToList();
		list2.Reverse();
		DateTime dateTime = DateTime.Now.AddDays(-7.0);
		for (int i = 0; i < list2.Count; i++)
		{
			BoardData boardData = list2[i];
			if (boardData != null)
			{
				string title = (string.IsNullOrWhiteSpace(boardData.Title) ? "—" : boardData.Title);
				string text = boardData.Text ?? "";
				list.Add(new
				{
					id = i + 1,
					title = title,
					note = text,
					text = text,
					author = (boardData.Name ?? ""),
					uuid = boardData.UUId,
					editable = (canEditAll || (memberUuid > 0 && boardData.UUId == memberUuid)),
					date = boardData.Time.ToString("dd.MM.yyyy HH:mm"),
					archived = (boardData.Time < dateTime)
				});
			}
		}
		return list;
	}
}
