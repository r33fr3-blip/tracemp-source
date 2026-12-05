using System;
using System.IO;
using System.Text;
using MySql.Data.MySqlClient;
using Redage.SDK.Models;

namespace NeptuneEvo.Functions;

public static class BackupSql
{
	public static void Backup(MysqlSettings config)
	{
		try
		{
			Console.WriteLine($"[{DateTime.Now}] Backup Starting");
			using MySqlConnection mySqlConnection = new MySqlConnection(new MySqlConnectionStringBuilder
			{
				Server = config.Server,
				UserID = config.User,
				Password = config.Password,
				Database = config.DataBase,
				SslMode = MySqlSslMode.Disabled
			}.ToString());
			using MySqlCommand cmd = new MySqlCommand
			{
				Connection = mySqlConnection
			};
			mySqlConnection.Open();
			using MySqlBackup mySqlBackup = new MySqlBackup(cmd);
			mySqlBackup.ExportInfo.MaxSqlLength = 1048576;
			mySqlBackup.ExportInfo.IntervalForProgressReport = 100;
			mySqlBackup.ExportInfo.TextEncoding = Encoding.UTF8;
			mySqlBackup.ExportInfo.EnableParallelProcessing = false;
			DateTime now = DateTime.Now;
			Directory.CreateDirectory("backups");
			string text = Path.Combine("backups", $"BD_{now:yyyy-MM-dd_HH-mm}.sql");
			mySqlBackup.ExportToFile(text);
			Console.WriteLine($"[{DateTime.Now}] Backup created: {text}");
		}
		catch (Exception arg)
		{
			Console.WriteLine($"[{DateTime.Now}] Backup Error: {arg}");
		}
	}
}
