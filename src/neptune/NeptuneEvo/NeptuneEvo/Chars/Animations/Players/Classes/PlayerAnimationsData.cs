using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySqlConnector;
using NeptuneEvo.Utils;
using NeptuneEvo.Utils.Sync;
using Redage.SDK;

namespace NeptuneEvo.Chars.Animations.Players.Classes;

public class PlayerAnimationsData
{
	public int UUID { get; set; }

	public List<string> PurchasedAnimations { get; set; } = new List<string>();

	public List<string> FavouriteAnimations { get; set; } = new List<string>();

	public void Create()
	{
		if (Trigger.IsOnMainThread)
		{
			Trigger.SetDefaultTask((CancellationToken ct) =>
			{
				Create();
				return Task.CompletedTask;
			}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "Create", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Chars\\Animations\\Players\\Classes\\PlayerAnimationsData.cs", 21);
			return;
		}
		using (PlayerSyncLocks.AcquireCharacterLock(UUID))
		{
			Controller.PurchasedPlayerAnimations.TryAdd(UUID, this);
			using (MySqlCommand mySqlCommand = new MySqlCommand("SELECT `purchased`, `favourites` FROM `e-dev_animations` WHERE `uuid`=@uuid LIMIT 1"))
			{
				mySqlCommand.Parameters.AddWithValue("@uuid", UUID);
				DataTable dataTable = MySQL.QueryRead(mySqlCommand);
				if (dataTable != null && dataTable.Rows.Count > 0)
				{
					MergeFromRow(dataTable.Rows[0]);
					Update();
					return;
				}
			}
			using MySqlCommand mySqlCommand2 = new MySqlCommand("INSERT IGNORE INTO `e-dev_animations` (`uuid`, `purchased`, `favourites`) VALUES (@uuid, @purchased, @favourites)");
			mySqlCommand2.Parameters.AddWithValue("@uuid", UUID);
			mySqlCommand2.Parameters.AddWithValue("@purchased", AnimationKeyStorage.Serialize(PurchasedAnimations));
			mySqlCommand2.Parameters.AddWithValue("@favourites", AnimationKeyStorage.Serialize(FavouriteAnimations));
			MySQL.Query(mySqlCommand2);
			using MySqlCommand mySqlCommand3 = new MySqlCommand("SELECT `purchased`, `favourites` FROM `e-dev_animations` WHERE `uuid`=@uuid LIMIT 1");
			mySqlCommand3.Parameters.AddWithValue("@uuid", UUID);
			DataTable dataTable2 = MySQL.QueryRead(mySqlCommand3);
			if (dataTable2 != null && dataTable2.Rows.Count > 0)
			{
				MergeFromRow(dataTable2.Rows[0]);
				Update();
			}
		}
	}

	private void MergeFromRow(DataRow row)
	{
		List<string> list = AnimationKeyStorage.Deserialize(row["purchased"]?.ToString(), out var needsRewrite);
		List<string> list2 = AnimationKeyStorage.Deserialize(row["favourites"]?.ToString(), out needsRewrite);
		foreach (string item in AnimationKeyStorage.NormalizeList(PurchasedAnimations))
		{
			if (!list.Contains(item))
			{
				list.Add(item);
			}
		}
		foreach (string item2 in AnimationKeyStorage.NormalizeList(FavouriteAnimations))
		{
			if (!list2.Contains(item2))
			{
				list2.Add(item2);
			}
		}
		PurchasedAnimations = list;
		FavouriteAnimations = list2;
	}

	public void Update()
	{
		int uUID = UUID;
		string item = AnimationKeyStorage.Serialize(PurchasedAnimations);
		string item2 = AnimationKeyStorage.Serialize(FavouriteAnimations);
		LatestSqlWrites.Put("animations:" + uUID, "UPDATE `e-dev_animations` SET `purchased`=@p, `favourites`=@f WHERE `uuid`=@u", ("@u", uUID), ("@p", item), ("@f", item2));
	}
}
