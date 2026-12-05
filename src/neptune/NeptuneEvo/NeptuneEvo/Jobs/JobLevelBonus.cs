using System;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Handles;
using Redage.SDK;

namespace NeptuneEvo.Jobs;

public static class JobLevelBonus
{
	private static readonly nLog Log = new nLog("Jobs.JobLevelBonus");

	public static (byte, float) GetPlayerJobLevelBonus(sbyte jobId, int points)
	{
		try
		{
			switch (jobId)
			{
			case 0:
				if (points >= 700 && points <= 2099)
				{
					return (1, 1.05f);
				}
				if (points >= 2100 && points <= 4499)
				{
					return (2, 1.1f);
				}
				if (points >= 4500 && points <= 7499)
				{
					return (3, 1.12f);
				}
				if (points >= 7500 && points <= 14999)
				{
					return (4, 1.15f);
				}
				if (points >= 15000)
				{
					return (5, 1.2f);
				}
				return (0, 1f);
			case 1:
				if (points >= 2000 && points <= 5999)
				{
					return (1, 1.05f);
				}
				if (points >= 6000 && points <= 11999)
				{
					return (2, 1.1f);
				}
				if (points >= 12000 && points <= 19999)
				{
					return (3, 1.12f);
				}
				if (points >= 20000 && points <= 39999)
				{
					return (4, 1.15f);
				}
				if (points >= 40000)
				{
					return (5, 1.2f);
				}
				return (0, 1f);
			case 2:
				if (points >= 200 && points <= 599)
				{
					return (1, 1.05f);
				}
				if (points >= 600 && points <= 1199)
				{
					return (2, 1.1f);
				}
				if (points >= 1200 && points <= 1999)
				{
					return (3, 1.12f);
				}
				if (points >= 2000 && points <= 3999)
				{
					return (4, 1.15f);
				}
				if (points >= 4000)
				{
					return (5, 1.2f);
				}
				return (0, 1f);
			case 3:
				if (points >= 25 && points <= 74)
				{
					return (1, 1f);
				}
				if (points >= 75 && points <= 199)
				{
					return (2, 1f);
				}
				if (points >= 200 && points <= 499)
				{
					return (3, 1f);
				}
				if (points >= 500 && points <= 999)
				{
					return (4, 1f);
				}
				if (points >= 1000)
				{
					return (5, 1f);
				}
				return (0, 1f);
			case 4:
				if (points >= 3000 && points <= 9999)
				{
					return (1, 1.05f);
				}
				if (points >= 10000 && points <= 19999)
				{
					return (2, 1.1f);
				}
				if (points >= 20000 && points <= 34999)
				{
					return (3, 1.12f);
				}
				if (points >= 35000 && points <= 69999)
				{
					return (4, 1.15f);
				}
				if (points >= 70000)
				{
					return (5, 1.2f);
				}
				return (0, 1f);
			case 5:
				if (points >= 10 && points <= 24)
				{
					return (1, 1f);
				}
				if (points >= 25 && points <= 49)
				{
					return (2, 1f);
				}
				if (points >= 50 && points <= 99)
				{
					return (3, 1f);
				}
				if (points >= 100 && points <= 249)
				{
					return (4, 1f);
				}
				if (points >= 250)
				{
					return (5, 1f);
				}
				return (0, 1f);
			case 6:
				if (points >= 30 && points <= 89)
				{
					return (1, 1f);
				}
				if (points >= 90 && points <= 199)
				{
					return (2, 1f);
				}
				if (points >= 200 && points <= 349)
				{
					return (3, 1f);
				}
				if (points >= 350 && points <= 699)
				{
					return (4, 1f);
				}
				if (points >= 700)
				{
					return (5, 1f);
				}
				return (0, 1f);
			case 7:
				if (points >= 150 && points <= 399)
				{
					return (1, 1.05f);
				}
				if (points >= 400 && points <= 899)
				{
					return (2, 1.1f);
				}
				if (points >= 900 && points <= 1499)
				{
					return (3, 1.12f);
				}
				if (points >= 1500 && points <= 2999)
				{
					return (4, 1.15f);
				}
				if (points >= 3000)
				{
					return (5, 1.2f);
				}
				return (0, 1f);
			default:
				return (0, 1f);
			}
		}
		catch (Exception ex)
		{
			Log.Write("GetPlayerJobLevelBonus Exception: " + ex.ToString());
			return (0, 1f);
		}
	}

	public static int[] GetPlayerJobsNextLevel(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return new int[8] { 700, 2000, 200, 25, 3000, 10, 30, 150 };
			}
			int[] array = new int[8] { 700, 2000, 200, 25, 3000, 10, 30, 150 };
			for (int i = 0; i <= 7; i++)
			{
				if (characterData.JobSkills.ContainsKey(i))
				{
					int num = characterData.JobSkills[i];
					int num2 = 250;
					switch (i)
					{
					case 0:
						if (num >= 700 && num <= 2099)
						{
							num2 = 2100;
						}
						else if (num >= 2100 && num <= 4499)
						{
							num2 = 4500;
						}
						else if (num >= 4500 && num <= 7499)
						{
							num2 = 7500;
						}
						else
						{
							num2 = ((num < 7500) ? 700 : 15000);
						}
						break;
					case 1:
						if (num >= 2000 && num <= 5999)
						{
							num2 = 6000;
						}
						else if (num >= 6000 && num <= 11999)
						{
							num2 = 12000;
						}
						else if (num >= 12000 && num <= 19999)
						{
							num2 = 20000;
						}
						else
						{
							num2 = ((num < 20000) ? 2000 : 40000);
						}
						break;
					case 2:
						if (num >= 200 && num <= 599)
						{
							num2 = 600;
						}
						else if (num >= 600 && num <= 1199)
						{
							num2 = 1200;
						}
						else if (num >= 1200 && num <= 1999)
						{
							num2 = 2000;
						}
						else
						{
							num2 = ((num < 2000) ? 200 : 4000);
						}
						break;
					case 3:
						if (num >= 25 && num <= 74)
						{
							num2 = 75;
						}
						else if (num >= 75 && num <= 199)
						{
							num2 = 200;
						}
						else if (num >= 200 && num <= 499)
						{
							num2 = 500;
						}
						else
						{
							num2 = ((num < 500) ? 25 : 1000);
						}
						break;
					case 4:
						if (num >= 3000 && num <= 9999)
						{
							num2 = 10000;
						}
						else if (num >= 10000 && num <= 19999)
						{
							num2 = 20000;
						}
						else if (num >= 20000 && num <= 34999)
						{
							num2 = 35000;
						}
						else
						{
							num2 = ((num < 35000) ? 3000 : 70000);
						}
						break;
					case 5:
						if (num >= 10 && num <= 24)
						{
							num2 = 25;
						}
						else if (num >= 25 && num <= 49)
						{
							num2 = 50;
						}
						else if (num >= 50 && num <= 99)
						{
							num2 = 100;
						}
						else
						{
							num2 = ((num < 100) ? 10 : 250);
						}
						break;
					case 6:
						if (num >= 30 && num <= 89)
						{
							num2 = 90;
						}
						else if (num >= 90 && num <= 199)
						{
							num2 = 200;
						}
						else if (num >= 200 && num <= 349)
						{
							num2 = 350;
						}
						else
						{
							num2 = ((num < 350) ? 30 : 700);
						}
						break;
					case 7:
						if (num >= 150 && num <= 399)
						{
							num2 = 400;
						}
						else if (num >= 400 && num <= 899)
						{
							num2 = 900;
						}
						else if (num >= 900 && num <= 1499)
						{
							num2 = 1500;
						}
						else
						{
							num2 = ((num < 1500) ? 150 : 3000);
						}
						break;
					}
					array[i] = num2;
				}
			}
			return array;
		}
		catch (Exception ex)
		{
			Log.Write("GetPlayerJobsNextLevel Exception: " + ex.ToString());
			return new int[8] { 700, 2000, 200, 25, 3000, 10, 30, 150 };
		}
	}
}
