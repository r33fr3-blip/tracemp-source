using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Database;
using GTANetworkAPI;
using LinqToDB;
using LinqToDB.Linq;
using Localization;
using NeptuneEvo.Accounts;
using NeptuneEvo.Accounts.Models;
using NeptuneEvo.AdminDuty;
using NeptuneEvo.Anticheat;
using NeptuneEvo.Character;
using NeptuneEvo.Character.Create;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Chars;
using NeptuneEvo.CustomEvents.Generated;
using NeptuneEvo.Debugs;
using NeptuneEvo.Handles;
using NeptuneEvo.Players;
using NeptuneEvo.Players.Models;
using NeptuneEvo.Utils;
using NeptuneEvo.World.Creator;
using Newtonsoft.Json;
using Redage.SDK;

namespace NeptuneEvo.Core;

internal class Customization : Script
{
	private static readonly nLog Log = new nLog("Core.Customization");

	public static IReadOnlyDictionary<bool, Dictionary<int, int>> CorrectTorso = new Dictionary<bool, Dictionary<int, int>>
	{
		{
			true,
			new Dictionary<int, int>
			{
				{ 0, 0 },
				{ 1, 0 },
				{ 2, 2 },
				{ 3, 14 },
				{ 4, 14 },
				{ 5, 5 },
				{ 6, 14 },
				{ 7, 14 },
				{ 8, 8 },
				{ 9, 0 },
				{ 10, 14 },
				{ 11, 15 },
				{ 12, 12 },
				{ 13, 11 },
				{ 14, 12 },
				{ 15, 15 },
				{ 16, 0 },
				{ 17, 5 },
				{ 18, 0 },
				{ 19, 14 },
				{ 20, 14 },
				{ 21, 15 },
				{ 22, 0 },
				{ 23, 14 },
				{ 24, 14 },
				{ 25, 15 },
				{ 26, 11 },
				{ 27, 14 },
				{ 28, 14 },
				{ 29, 14 },
				{ 30, 14 },
				{ 31, 14 },
				{ 32, 14 },
				{ 33, 0 },
				{ 34, 0 },
				{ 35, 14 },
				{ 36, 5 },
				{ 37, 14 },
				{ 38, 8 },
				{ 39, 0 },
				{ 40, 15 },
				{ 41, 12 },
				{ 42, 11 },
				{ 43, 11 },
				{ 44, 0 },
				{ 45, 15 },
				{ 46, 14 },
				{ 47, 0 },
				{ 48, 1 },
				{ 49, 1 },
				{ 50, 1 },
				{ 51, 1 },
				{ 52, 2 },
				{ 53, 0 },
				{ 54, 1 },
				{ 55, 0 },
				{ 56, 0 },
				{ 57, 0 },
				{ 58, 14 },
				{ 59, 14 },
				{ 60, 15 },
				{ 61, 0 },
				{ 62, 14 },
				{ 63, 5 },
				{ 64, 14 },
				{ 65, 14 },
				{ 66, 15 },
				{ 67, 1 },
				{ 68, 14 },
				{ 69, 14 },
				{ 70, 14 },
				{ 71, 0 },
				{ 72, 14 },
				{ 73, 0 },
				{ 74, 14 },
				{ 75, 11 },
				{ 76, 14 },
				{ 77, 14 },
				{ 78, 14 },
				{ 79, 14 },
				{ 80, 0 },
				{ 81, 0 },
				{ 82, 0 },
				{ 83, 0 },
				{ 84, 1 },
				{ 85, 1 },
				{ 86, 1 },
				{ 87, 1 },
				{ 88, 14 },
				{ 89, 14 },
				{ 90, 14 },
				{ 91, 15 },
				{ 92, 6 },
				{ 93, 0 },
				{ 94, 0 },
				{ 95, 11 },
				{ 96, 11 },
				{ 97, 0 },
				{ 98, 0 },
				{ 99, 14 },
				{ 100, 14 },
				{ 101, 14 },
				{ 102, 14 },
				{ 103, 14 },
				{ 104, 14 },
				{ 105, 11 },
				{ 106, 14 },
				{ 107, 14 },
				{ 108, 14 },
				{ 109, 5 },
				{ 110, 1 },
				{ 111, 4 },
				{ 112, 14 },
				{ 113, 6 },
				{ 114, 14 },
				{ 115, 14 },
				{ 116, 14 },
				{ 117, 6 },
				{ 118, 14 },
				{ 119, 14 },
				{ 120, 6 },
				{ 121, 14 },
				{ 122, 14 },
				{ 123, 11 },
				{ 124, 14 },
				{ 125, 14 },
				{ 126, 1 },
				{ 127, 14 },
				{ 128, 0 },
				{ 129, 0 },
				{ 130, 14 },
				{ 131, 0 },
				{ 132, 0 },
				{ 133, 0 },
				{ 134, 0 },
				{ 135, 0 },
				{ 136, 14 },
				{ 137, 6 },
				{ 138, 14 },
				{ 139, 12 },
				{ 140, 14 },
				{ 141, 6 },
				{ 142, 14 },
				{ 143, 14 },
				{ 144, 6 },
				{ 145, 14 },
				{ 146, 0 },
				{ 147, 4 },
				{ 148, 4 },
				{ 149, 14 },
				{ 150, 14 },
				{ 151, 14 },
				{ 152, 14 },
				{ 153, 14 },
				{ 154, 14 },
				{ 155, 14 },
				{ 156, 14 },
				{ 157, 15 },
				{ 158, 15 },
				{ 159, 15 },
				{ 160, 15 },
				{ 161, 14 },
				{ 162, 15 },
				{ 163, 14 },
				{ 164, 0 },
				{ 165, 0 },
				{ 166, 14 },
				{ 167, 14 },
				{ 168, 14 },
				{ 169, 14 },
				{ 170, 15 },
				{ 171, 1 },
				{ 172, 14 },
				{ 173, 15 },
				{ 174, 14 },
				{ 175, 15 },
				{ 176, 15 },
				{ 177, 15 },
				{ 178, 1 },
				{ 179, 15 },
				{ 180, 15 },
				{ 181, 15 },
				{ 182, 1 },
				{ 183, 14 },
				{ 184, 14 },
				{ 185, 14 },
				{ 186, 14 },
				{ 187, 14 },
				{ 188, 14 },
				{ 189, 14 },
				{ 190, 14 },
				{ 191, 14 },
				{ 192, 14 },
				{ 193, 0 },
				{ 194, 1 },
				{ 195, 1 },
				{ 196, 1 },
				{ 197, 1 },
				{ 198, 1 },
				{ 199, 1 },
				{ 200, 1 },
				{ 201, 3 },
				{ 202, 4 },
				{ 203, 1 },
				{ 204, 6 },
				{ 205, 5 },
				{ 206, 5 },
				{ 207, 5 },
				{ 208, 0 },
				{ 209, 0 },
				{ 210, 0 },
				{ 211, 0 },
				{ 212, 14 },
				{ 213, 15 },
				{ 214, 14 },
				{ 215, 14 },
				{ 216, 15 },
				{ 217, 14 },
				{ 218, 14 },
				{ 219, 15 },
				{ 220, 14 },
				{ 221, 14 },
				{ 222, 11 },
				{ 223, 5 },
				{ 224, 1 },
				{ 225, 8 },
				{ 226, 0 },
				{ 227, 4 },
				{ 228, 4 },
				{ 229, 14 },
				{ 230, 14 },
				{ 231, 4 },
				{ 232, 14 },
				{ 233, 14 },
				{ 234, 11 },
				{ 235, 0 },
				{ 236, 0 },
				{ 237, 5 },
				{ 238, 2 },
				{ 239, 2 },
				{ 240, 14 },
				{ 241, 2 },
				{ 242, 2 },
				{ 243, 4 },
				{ 244, 6 },
				{ 245, 4 },
				{ 246, 3 },
				{ 247, 2 },
				{ 248, 6 },
				{ 249, 6 },
				{ 250, 0 },
				{ 251, 12 },
				{ 252, 0 },
				{ 253, 12 },
				{ 254, 12 },
				{ 255, 0 },
				{ 256, 0 },
				{ 257, 0 },
				{ 258, 0 },
				{ 259, 0 },
				{ 260, 0 },
				{ 261, 0 },
				{ 262, 14 }
			}
		},
		{
			false,
			new Dictionary<int, int>
			{
				{ 0, 0 },
				{ 1, 5 },
				{ 2, 2 },
				{ 3, 3 },
				{ 4, 4 },
				{ 5, 4 },
				{ 6, 5 },
				{ 7, 5 },
				{ 8, 5 },
				{ 9, 0 },
				{ 10, 5 },
				{ 11, 4 },
				{ 12, 12 },
				{ 13, 15 },
				{ 14, 14 },
				{ 15, 15 },
				{ 16, 15 },
				{ 17, 0 },
				{ 18, 15 },
				{ 19, 15 },
				{ 20, 5 },
				{ 21, 4 },
				{ 22, 4 },
				{ 23, 4 },
				{ 24, 5 },
				{ 25, 5 },
				{ 26, 12 },
				{ 27, 0 },
				{ 28, 15 },
				{ 29, 9 },
				{ 30, 2 },
				{ 31, 5 },
				{ 32, 4 },
				{ 33, 4 },
				{ 34, 6 },
				{ 35, 5 },
				{ 36, 4 },
				{ 37, 4 },
				{ 38, 2 },
				{ 39, 1 },
				{ 40, 2 },
				{ 41, 5 },
				{ 42, 5 },
				{ 43, 3 },
				{ 44, 3 },
				{ 45, 3 },
				{ 46, 3 },
				{ 47, 3 },
				{ 48, 14 },
				{ 49, 14 },
				{ 50, 14 },
				{ 51, 6 },
				{ 52, 6 },
				{ 53, 5 },
				{ 54, 5 },
				{ 55, 5 },
				{ 56, 14 },
				{ 57, 5 },
				{ 58, 5 },
				{ 59, 5 },
				{ 60, 14 },
				{ 61, 3 },
				{ 62, 5 },
				{ 63, 5 },
				{ 64, 5 },
				{ 65, 5 },
				{ 66, 6 },
				{ 67, 2 },
				{ 68, 0 },
				{ 69, 0 },
				{ 70, 0 },
				{ 71, 0 },
				{ 72, 0 },
				{ 73, 14 },
				{ 74, 15 },
				{ 75, 9 },
				{ 76, 9 },
				{ 77, 9 },
				{ 78, 9 },
				{ 79, 9 },
				{ 80, 9 },
				{ 81, 9 },
				{ 82, 15 },
				{ 83, 9 },
				{ 84, 14 },
				{ 85, 14 },
				{ 86, 9 },
				{ 87, 9 },
				{ 88, 0 },
				{ 89, 0 },
				{ 90, 6 },
				{ 91, 6 },
				{ 92, 5 },
				{ 93, 5 },
				{ 94, 5 },
				{ 95, 5 },
				{ 96, 4 },
				{ 97, 5 },
				{ 98, 5 },
				{ 99, 5 },
				{ 100, 0 },
				{ 101, 15 },
				{ 102, 3 },
				{ 103, 3 },
				{ 104, 5 },
				{ 105, 4 },
				{ 106, 6 },
				{ 107, 6 },
				{ 108, 6 },
				{ 109, 6 },
				{ 110, 6 },
				{ 111, 4 },
				{ 112, 4 },
				{ 113, 4 },
				{ 114, 4 },
				{ 115, 4 },
				{ 116, 4 },
				{ 117, 11 },
				{ 118, 11 },
				{ 119, 11 },
				{ 120, 6 },
				{ 121, 6 },
				{ 122, 2 },
				{ 123, 2 },
				{ 124, 0 },
				{ 125, 14 },
				{ 126, 14 },
				{ 127, 14 },
				{ 128, 14 },
				{ 129, 14 },
				{ 130, 0 },
				{ 131, 3 },
				{ 132, 2 },
				{ 133, 5 },
				{ 134, 0 },
				{ 135, 3 },
				{ 136, 3 },
				{ 137, 5 },
				{ 138, 6 },
				{ 139, 5 },
				{ 140, 5 },
				{ 141, 14 },
				{ 142, 9 },
				{ 143, 5 },
				{ 144, 3 },
				{ 145, 3 },
				{ 146, 7 },
				{ 147, 1 },
				{ 148, 5 },
				{ 149, 5 },
				{ 150, 0 },
				{ 151, 0 },
				{ 152, 7 },
				{ 153, 5 },
				{ 154, 15 },
				{ 155, 15 },
				{ 156, 15 },
				{ 157, 15 },
				{ 158, 15 },
				{ 159, 15 },
				{ 160, 15 },
				{ 161, 11 },
				{ 162, 0 },
				{ 163, 5 },
				{ 164, 5 },
				{ 165, 5 },
				{ 166, 5 },
				{ 167, 15 },
				{ 168, 15 },
				{ 169, 15 },
				{ 170, 15 },
				{ 171, 15 },
				{ 172, 14 },
				{ 173, 15 },
				{ 174, 15 },
				{ 175, 15 },
				{ 176, 15 },
				{ 177, 15 },
				{ 178, 15 },
				{ 179, 11 },
				{ 180, 3 },
				{ 181, 15 },
				{ 182, 15 },
				{ 183, 15 },
				{ 184, 14 },
				{ 185, 6 },
				{ 186, 6 },
				{ 187, 6 },
				{ 188, 6 },
				{ 189, 6 },
				{ 190, 6 },
				{ 191, 6 },
				{ 192, 5 },
				{ 193, 5 },
				{ 194, 4 },
				{ 195, 4 },
				{ 196, 1 },
				{ 197, 1 },
				{ 198, 1 },
				{ 199, 1 },
				{ 200, 1 },
				{ 201, 1 },
				{ 202, 2 },
				{ 203, 8 },
				{ 204, 4 },
				{ 205, 2 },
				{ 206, 1 },
				{ 207, 4 },
				{ 208, 11 },
				{ 209, 11 },
				{ 210, 11 },
				{ 211, 11 },
				{ 212, 0 },
				{ 213, 1 },
				{ 214, 1 },
				{ 215, 1 },
				{ 216, 5 },
				{ 217, 4 },
				{ 218, 0 },
				{ 219, 5 },
				{ 220, 15 },
				{ 221, 15 },
				{ 222, 15 },
				{ 223, 15 },
				{ 224, 14 },
				{ 225, 15 },
				{ 226, 11 },
				{ 227, 3 },
				{ 228, 3 },
				{ 229, 4 },
				{ 230, 0 },
				{ 231, 0 },
				{ 232, 0 },
				{ 233, 11 },
				{ 234, 6 },
				{ 235, 1 },
				{ 236, 14 },
				{ 237, 3 },
				{ 238, 3 },
				{ 239, 3 },
				{ 240, 5 },
				{ 241, 3 },
				{ 242, 6 },
				{ 243, 6 },
				{ 244, 9 },
				{ 245, 14 },
				{ 246, 14 },
				{ 247, 4 },
				{ 248, 5 },
				{ 249, 14 },
				{ 250, 0 },
				{ 251, 3 },
				{ 252, 1 },
				{ 253, 9 }
			}
		}
	};

	public static IReadOnlyDictionary<bool, Dictionary<int, int>> EmtptySlots = new Dictionary<bool, Dictionary<int, int>>
	{
		{
			true,
			new Dictionary<int, int>
			{
				{ 1, 0 },
				{ 3, 15 },
				{ 4, 21 },
				{ 5, 0 },
				{ 6, 34 },
				{ 7, 0 },
				{ 8, 15 },
				{ 9, 0 },
				{ 10, 0 },
				{ 11, 15 }
			}
		},
		{
			false,
			new Dictionary<int, int>
			{
				{ 1, 0 },
				{ 3, 15 },
				{ 4, 15 },
				{ 5, 0 },
				{ 6, 35 },
				{ 7, 0 },
				{ 8, 6 },
				{ 9, 0 },
				{ 10, 0 },
				{ 11, 15 }
			}
		}
	};

	public static List<Clothes> Masks = new List<Clothes>
	{
		new Clothes(1, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(2, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(3, new List<int> { 0 }, 15000),
		new Clothes(4, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(5, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(6, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(7, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(8, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(9, new List<int> { 0 }, 15000),
		new Clothes(10, new List<int> { 0 }, 15000),
		new Clothes(13, new List<int> { 0 }, 15000),
		new Clothes(14, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15
		}, 15000),
		new Clothes(15, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(16, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, 15000),
		new Clothes(17, new List<int> { 0, 1 }, 15000),
		new Clothes(18, new List<int> { 0, 1 }, 15000),
		new Clothes(19, new List<int> { 0, 1 }, 15000),
		new Clothes(20, new List<int> { 0, 1 }, 15000),
		new Clothes(21, new List<int> { 0, 1 }, 15000),
		new Clothes(22, new List<int> { 0, 1 }, 15000),
		new Clothes(23, new List<int> { 0, 1 }, 15000),
		new Clothes(24, new List<int> { 0, 1 }, 15000),
		new Clothes(25, new List<int> { 0, 1 }, 15000),
		new Clothes(26, new List<int> { 0, 1 }, 15000),
		new Clothes(28, new List<int> { 0, 1, 2, 3, 4 }, 15000),
		new Clothes(29, new List<int> { 0, 1, 2, 3, 4 }, 15000),
		new Clothes(30, new List<int> { 0 }, 15000),
		new Clothes(31, new List<int> { 0 }, 15000),
		new Clothes(32, new List<int> { 0 }, 15000),
		new Clothes(34, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(35, new List<int> { 0 }, 5000),
		new Clothes(37, new List<int> { 0 }, 5000),
		new Clothes(38, new List<int> { 0 }, 15000),
		new Clothes(39, new List<int> { 0, 1 }, 15000),
		new Clothes(40, new List<int> { 0, 1 }, 15000),
		new Clothes(41, new List<int> { 0, 1 }, 15000),
		new Clothes(42, new List<int> { 0, 1 }, 15000),
		new Clothes(46, new List<int> { 0 }, 15000),
		new Clothes(49, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(50, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 15000),
		new Clothes(51, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 5500),
		new Clothes(52, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10
		}, 5000),
		new Clothes(53, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, 5000),
		new Clothes(54, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10
		}, 5000),
		new Clothes(56, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, 15000),
		new Clothes(57, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21
		}, 5500),
		new Clothes(58, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 5000),
		new Clothes(59, new List<int> { 0 }, 15000),
		new Clothes(60, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(61, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(62, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(63, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(64, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(65, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(68, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(72, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(76, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(79, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(80, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(81, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(82, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(83, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(84, new List<int> { 0 }, 15000),
		new Clothes(86, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(87, new List<int> { 0, 1 }, 15000),
		new Clothes(88, new List<int> { 0, 1 }, 15000),
		new Clothes(89, new List<int> { 0, 1, 2, 3, 4 }, 15000),
		new Clothes(93, new List<int> { 0, 1, 2, 3, 4, 5 }, 15000),
		new Clothes(94, new List<int> { 0, 1, 2, 3, 4, 5 }, 15000),
		new Clothes(95, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 }, 15000),
		new Clothes(96, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(97, new List<int> { 0, 1, 2, 3, 4, 5 }, 15000),
		new Clothes(98, new List<int> { 0 }, 15000),
		new Clothes(99, new List<int> { 0, 1, 2, 3, 4, 5 }, 15000),
		new Clothes(100, new List<int> { 0, 1, 2, 3, 4, 5 }, 15000),
		new Clothes(101, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15
		}, 15000),
		new Clothes(103, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(104, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(105, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23
		}, 15000),
		new Clothes(106, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(108, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23
		}, 15000),
		new Clothes(110, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(111, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 5500),
		new Clothes(112, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(113, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21
		}, 5500),
		new Clothes(115, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(117, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20
		}, 5500),
		new Clothes(118, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 5500),
		new Clothes(119, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24
		}, 4700),
		new Clothes(128, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15
		}, 15000),
		new Clothes(129, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17
		}, 15000),
		new Clothes(130, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18
		}, 15000),
		new Clothes(131, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(132, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24, 25
		}, 15000),
		new Clothes(133, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16
		}, 15000),
		new Clothes(135, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13
		}, 15000),
		new Clothes(136, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15
		}, 15000),
		new Clothes(138, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11
		}, 15000),
		new Clothes(137, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 }, 15000),
		new Clothes(142, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11
		}, 15000),
		new Clothes(146, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16
		}, 15000),
		new Clothes(147, new List<int> { 0 }, 15000),
		new Clothes(156, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(157, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(158, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(159, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(160, new List<int> { 0 }, 15000),
		new Clothes(161, new List<int> { 0 }, 15000),
		new Clothes(162, new List<int> { 0 }, 15000),
		new Clothes(163, new List<int> { 0 }, 15000),
		new Clothes(165, new List<int> { 0 }, 15000),
		new Clothes(167, new List<int> { 0 }, 15000),
		new Clothes(168, new List<int> { 0 }, 15000),
		new Clothes(170, new List<int> { 0 }, 15000),
		new Clothes(171, new List<int> { 0 }, 15000),
		new Clothes(172, new List<int> { 0, 1, 2 }, 15000),
		new Clothes(173, new List<int> { 0 }, 15000),
		new Clothes(174, new List<int>
		{
			0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
			10, 11, 12, 13, 14, 15, 16, 17, 18, 19,
			20, 21, 22, 23, 24
		}, 15000),
		new Clothes(176, new List<int> { 0, 1, 2, 3 }, 15000),
		new Clothes(177, new List<int> { 0 }, 15000),
		new Clothes(179, new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 }, 15000)
	};

	private static int SpawnIndex;

	public static SpawnData[] SpawnPoints = new SpawnData[9]
	{
		new SpawnData(0, new Vector3(-3134.7878f, 1131.6594f, 20.695017f), new Vector3(0f, 0f, 178.87212f), new Vector3(-3129.855f, 1127.1787f, 20.62076f), new Vector3(0f, 0f, 87.68013f)),
		new SpawnData(1, new Vector3(-1041.6423f, -2744.8398f, 21.359406f), new Vector3(0f, 0f, -30.22883f), new Vector3(-1039.4786f, -2731.5173f, 20.169294f), new Vector3(0f, 0f, -156.99574f)),
		new SpawnData(2, new Vector3(-824.04034f, -1221.9774f, 7.3654094f), new Vector3(0f, 0f, 49.177387f), new Vector3(-832.39746f, -1215.1273f, 6.9346423f), new Vector3(0f, 0f, -128.35358f)),
		new SpawnData(3, new Vector3(433.6874f, -622.6153f, 28.500076f), new Vector3(0f, 0f, 84.19657f), new Vector3(429.7227f, -626.8733f, 28.500042f), new Vector3(0f, 0f, 4.0626917f)),
		new SpawnData(4, new Vector3(-1223.6011f, -175.5632f, 39.32538f), new Vector3(0f, 0f, 145.5718f), new Vector3(-1230.2837f, -176.69928f, 39.335873f), new Vector3(0f, 0f, -109.70381f)),
		new SpawnData(5, new Vector3(-1277.6783f, 309.59085f, 65.51167f), new Vector3(0f, 0f, 149.71428f), new Vector3(-1280.357f, 296.62622f, 64.96844f), new Vector3(0f, 0f, 0.73380816f)),
		new SpawnData(6, new Vector3(562.592f, 2738.2761f, 42.321182f), new Vector3(0f, 0f, -174.57408f), new Vector3(553.95197f, 2730.737f, 42.06018f), new Vector3(0f, 0f, -84.90046f)),
		new SpawnData(7, new Vector3(1528.745f, 3773.8635f, 34.511547f), new Vector3(0f, 0f, -149.49573f), new Vector3(1527.9276f, 3769.7397f, 34.51152f), new Vector3(0f, 0f, -6.6745424f)),
		new SpawnData(8, new Vector3(-155.33508f, 6422.634f, 31.915901f), new Vector3(0f, 0f, 51.830162f), new Vector3(-158.08925f, 6428.1f, 31.912699f), new Vector3(0f, 0f, -168.12831f))
	};

	public static int DimensionID = 1;

	private const int MaxOverlayId = 12;

	private const int MaxFaceFeatureIndex = 19;

	public static bool StripUnknownTattoos(Dictionary<int, List<Tattoo>>? tattoos)
	{
		if (tattoos == null)
		{
			return false;
		}
		if (!ClothesComponents.HasTattooCatalog())
		{
			return false;
		}
		bool result = false;
		int[] array = tattoos.Keys.ToArray();
		foreach (int key in array)
		{
			List<Tattoo> list = tattoos[key];
			if (list == null)
			{
				tattoos[key] = new List<Tattoo>();
				result = true;
			}
			else if (list.RemoveAll((Tattoo t) => t == null || !ClothesComponents.IsKnownTattoo(t.Dictionary, t.Hash)) > 0)
			{
				result = true;
			}
		}
		return result;
	}

	public static bool StripUnknownBarber(PlayerCustomization? custom)
	{
		if (custom == null)
		{
			return false;
		}
		if (!ClothesComponents.HasBarberCatalog())
		{
			return false;
		}
		bool male = custom.Gender == 0;
		bool changed = false;
		PlayerCustomization playerCustomization = custom;
		if (playerCustomization.Hair == null)
		{
			HairData hairData = (playerCustomization.Hair = new HairData(0, 0, 0));
		}
		if (!ClothesComponents.IsKnownBarber(male, ClothesComponents.BarberComponent.Hair, custom.Hair.Hair))
		{
			custom.Hair.Hair = 0;
			changed = true;
		}
		if (!ClothesComponents.IsKnownBarber(male, ClothesComponents.BarberComponent.Eyes, custom.EyeColor))
		{
			custom.EyeColor = 0;
			changed = true;
		}
		if (custom.Appearance == null)
		{
			return changed;
		}
		reset(ClothesComponents.BarberComponent.Beard, 1);
		reset(ClothesComponents.BarberComponent.Eyebrows, 2);
		reset(ClothesComponents.BarberComponent.Makeup, 4);
		reset(ClothesComponents.BarberComponent.Palette, 5);
		reset(ClothesComponents.BarberComponent.Lips, 8);
		reset(ClothesComponents.BarberComponent.Body, 10);
		return changed;
		void reset(ClothesComponents.BarberComponent component, int index)
		{
			if (index >= 0 && index < custom.Appearance.Length)
			{
				AppearanceItem appearanceItem = custom.Appearance[index];
				if (appearanceItem == null)
				{
					custom.Appearance[index] = new AppearanceItem(255, 1f, 0);
					changed = true;
				}
				else if (!ClothesComponents.IsKnownBarber(male, component, appearanceItem.Value))
				{
					appearanceItem.Value = 255;
					changed = true;
				}
			}
		}
	}

	public static async Task SweepUnknownTattoosFromDatabase()
	{
		_ = 2;
		try
		{
			bool stripTattoos = ClothesComponents.HasTattooCatalog();
			bool stripBarber = ClothesComponents.HasBarberCatalog();
			if (!stripTattoos && !stripBarber)
			{
				return;
			}
			await using ServerBD db = ServerDb.OpenMain();
			var list = await LinqToDBAsyncCompatibility.ToListAsync(db.Customization.Select((Customizations c) => new { c.Uuid, c.Tattoos, c.Hair, c.Appearance, c.Eyec, c.Gender }));
			int cleaned = 0;
			foreach (var row in list)
			{
				PlayerCustomization playerCustomization;
				try
				{
					playerCustomization = new PlayerCustomization
					{
						Gender = Convert.ToInt32(row.Gender.GetValueOrDefault()),
						Hair = (string.IsNullOrEmpty(row.Hair) ? new HairData(0, 0, 0) : (JsonConvert.DeserializeObject<HairData>(row.Hair) ?? new HairData(0, 0, 0))),
						Appearance = (JsonConvert.DeserializeObject<AppearanceItem[]>(row.Appearance ?? "[]") ?? Array.Empty<AppearanceItem>()),
						EyeColor = row.Eyec.GetValueOrDefault(),
						Tattoos = (JsonConvert.DeserializeObject<Dictionary<int, List<Tattoo>>>(row.Tattoos ?? "{}") ?? new Dictionary<int, List<Tattoo>>())
					};
				}
				catch
				{
					continue;
				}
				bool flag = stripTattoos && StripUnknownTattoos(playerCustomization.Tattoos);
				bool flag2 = stripBarber && StripUnknownBarber(playerCustomization);
				if (!flag && !flag2)
				{
					continue;
				}
				IUpdatable<Customizations> source = db.Customization.Where((Customizations c) => c.Uuid == row.Uuid).AsUpdatable();
				if (flag)
				{
					source = source.Set((Customizations c) => c.Tattoos, JsonConvert.SerializeObject(playerCustomization.Tattoos));
				}
				if (flag2)
				{
					source = source.Set((Customizations c) => c.Hair, JsonConvert.SerializeObject(playerCustomization.Hair)).Set((Customizations c) => c.Appearance, JsonConvert.SerializeObject(playerCustomization.Appearance)).Set((Customizations c) => c.Eyec, playerCustomization.EyeColor);
				}
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(source);
				cleaned++;
			}
			if (cleaned > 0)
			{
				Log.Write($"SweepUnknownCustomization cleaned {cleaned} characters");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"SweepUnknownTattoos Exception: {arg}");
		}
	}

	public static Vector3 GetSpawnPos()
	{
		if (SpawnPoints == null || SpawnPoints.Length == 0)
		{
			return new Vector3(0f, 0f, 72f);
		}
		int num = SpawnIndex;
		if (num < 0 || num >= SpawnPoints.Length)
		{
			num = 0;
		}
		Vector3 result = SpawnPoints[num]?.PlayerPosition ?? SpawnPoints.Select((SpawnData x) => x?.PlayerPosition).FirstOrDefault((Vector3 p) => p != null) ?? new Vector3(0f, 0f, 72f);
		if (++SpawnIndex >= SpawnPoints.Length)
		{
			SpawnIndex = 0;
		}
		return result;
	}

	public static Vector3 GetSpawnPos(int spawnId)
	{
		if (SpawnPoints == null || SpawnPoints.Length == 0)
		{
			return new Vector3(0f, 0f, 72f);
		}
		if (spawnId >= 0 && spawnId < SpawnPoints.Length)
		{
			Vector3 vector = SpawnPoints[spawnId]?.PlayerPosition;
			if (vector != null)
			{
				return vector;
			}
		}
		for (int i = 0; i < SpawnPoints.Length; i++)
		{
			Vector3 vector2 = SpawnPoints[i]?.PlayerPosition;
			if (vector2 != null)
			{
				return vector2;
			}
		}
		return new Vector3(0f, 0f, 72f);
	}

	public static int GetNearestSpawnId(Vector3 position)
	{
		if (SpawnPoints == null || SpawnPoints.Length == 0)
		{
			return 0;
		}
		if (position == null)
		{
			return 0;
		}
		float num = float.MaxValue;
		int num2 = -1;
		for (int i = 0; i < SpawnPoints.Length; i++)
		{
			Vector3 vector = SpawnPoints[i]?.PlayerPosition;
			if (!(vector == null))
			{
				float num3 = position.X - vector.X;
				float num4 = position.Y - vector.Y;
				float num5 = position.Z - vector.Z;
				float num6 = MathF.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
				if (num6 < num)
				{
					num = num6;
					num2 = i;
				}
			}
		}
		if (num2 < 0)
		{
			return 0;
		}
		return num2;
	}

	public static void ApplyCharacter(ExtPlayer player)
	{
		try
		{
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			PlayerCustomization customization = player.GetCustomization();
			if (customization == null)
			{
				return;
			}
			PlayerCustomization playerCustomization = customization;
			if (playerCustomization.Hair == null)
			{
				HairData hairData = (playerCustomization.Hair = new HairData(0, 0, 0));
			}
			playerCustomization = customization;
			if (playerCustomization.Tattoos == null)
			{
				Dictionary<int, List<Tattoo>> dictionary = (playerCustomization.Tattoos = new Dictionary<int, List<Tattoo>>());
			}
			StripUnknownTattoos(customization.Tattoos);
			StripUnknownBarber(customization);
			bool gender = characterData.Gender;
			ClothesComponents.ClearClothes(player, gender);
			ClothesComponents.SetSpecialClothes(player, 2, customization.Hair.Hair, 0);
			IEnumerable<Decoration> source = customization.Tattoos.Values.SelectMany((List<Tattoo> t) => t.Select((Tattoo tattoo) => new Decoration
			{
				Collection = NAPI.Util.GetHashKey(tattoo.Dictionary),
				Overlay = NAPI.Util.GetHashKey(tattoo.Hash)
			}));
			player.SetDecoration(source.ToArray());
			ApplyCharacterFace(player);
			NeptuneEvo.Chars.Repository.LoadAccessories(player);
			NeptuneEvo.AdminDuty.Repository.RefreshAdminClothes(player);
			AnticheatTac.SyncExpectedSkin(player);
		}
		catch (Exception ex)
		{
			Log.Write("ApplyCharacter Exception: " + ex.ToString());
		}
	}

	public static void ApplyHairFromCustom(ExtPlayer player)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyHairFromCustom(player);
				}, "ApplyHairFromCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1152);
			}
			else if (Main.SafeEntityExists(player))
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization?.Hair != null)
				{
					ClothesComponents.SetSpecialClothes(player, 2, customization.Hair.Hair, 0);
					NAPI.Player.SetPlayerHairColor(player, (byte)customization.Hair.Color, (byte)customization.Hair.HighlightColor);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyHairFromCustom Exception: " + ex.ToString());
		}
	}

	public static void ApplyEyeColorFromCustom(ExtPlayer player)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyEyeColorFromCustom(player);
				}, "ApplyEyeColorFromCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1176);
			}
			else if (Main.SafeEntityExists(player))
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization != null)
				{
					NAPI.Player.SetPlayerEyeColor(player, (byte)customization.EyeColor);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyEyeColorFromCustom Exception: " + ex.ToString());
		}
	}

	public static void ApplyAppearanceSlotFromCustom(ExtPlayer player, int slot)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyAppearanceSlotFromCustom(player, slot);
				}, "ApplyAppearanceSlotFromCustom", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1199);
			}
			else if (Main.SafeEntityExists(player))
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization?.Appearance != null && TryBuildHeadOverlay(customization.Appearance, slot, 0, out var overlay))
				{
					NAPI.Player.SetPlayerHeadOverlay(player, slot, overlay);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyAppearanceSlotFromCustom Exception: " + ex.ToString());
		}
	}

	public static void ApplyTattoo(ExtPlayer player, Tattoo tattoo)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyTattoo(player, tattoo);
				}, "ApplyTattoo", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1224);
			}
			else if (Main.SafeEntityExists(player) && tattoo != null && !string.IsNullOrEmpty(tattoo.Dictionary) && !string.IsNullOrEmpty(tattoo.Hash))
			{
				player.SetDecoration(new Decoration[1]
				{
					new Decoration
					{
						Collection = NAPI.Util.GetHashKey(tattoo.Dictionary),
						Overlay = NAPI.Util.GetHashKey(tattoo.Hash)
					}
				});
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyTattoo Exception: " + ex.ToString());
		}
	}

	public static void ApplyTattoos(ExtPlayer player)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				Trigger.SetMainTask(() =>
				{
					ApplyTattoos(player);
				}, "ApplyTattoos", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1254);
			}
			else
			{
				if (!Main.SafeEntityExists(player))
				{
					return;
				}
				PlayerCustomization customization = player.GetCustomization();
				if (customization?.Tattoos != null)
				{
					StripUnknownTattoos(customization.Tattoos);
					player.ClearDecorations();
					Decoration[] array = (from t in customization.Tattoos.Values.SelectMany((List<Tattoo> t) => t)
						where t != null && !string.IsNullOrEmpty(t.Dictionary) && !string.IsNullOrEmpty(t.Hash)
						select new Decoration
						{
							Collection = NAPI.Util.GetHashKey(t.Dictionary),
							Overlay = NAPI.Util.GetHashKey(t.Hash)
						}).ToArray();
					if (array.Length != 0)
					{
						player.SetDecoration(array);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyTattoos Exception: " + ex.ToString());
		}
	}

	private static bool TryValidateFaceFeature(int index, float scale)
	{
		if (index < 0 || index > 19)
		{
			return false;
		}
		if (float.IsNaN(scale) || float.IsInfinity(scale))
		{
			return false;
		}
		return true;
	}

	private static bool TryBuildHeadOverlay(AppearanceItem[] appearance, int slot, byte secondaryColor, out HeadOverlay overlay)
	{
		overlay = default;
		if (slot < 0 || slot > 12)
		{
			return false;
		}
		if (appearance == null || slot >= appearance.Length)
		{
			return false;
		}
		AppearanceItem appearanceItem = appearance[slot];
		if (appearanceItem == null)
		{
			return false;
		}
		if (float.IsNaN(appearanceItem.Opacity) || float.IsInfinity(appearanceItem.Opacity))
		{
			return false;
		}
		overlay = new HeadOverlay
		{
			Index = (byte)appearanceItem.Value,
			Opacity = appearanceItem.Opacity,
			Color = (byte)appearanceItem.Color,
			SecondaryColor = secondaryColor
		};
		return true;
	}

	public static void ApplyCharacterFace(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			PlayerCustomization customization = player.GetCustomization();
			if (customization == null)
			{
				return;
			}
			PlayerCustomization playerCustomization = customization;
			if (playerCustomization.Parents == null)
			{
				ParentData parentData = (playerCustomization.Parents = new ParentData(0, 0, 1f, 1f));
			}
			playerCustomization = customization;
			if (playerCustomization.Features == null)
			{
				float[] array = (playerCustomization.Features = Array.Empty<float>());
			}
			playerCustomization = customization;
			if (playerCustomization.Appearance == null)
			{
				AppearanceItem[] array3 = (playerCustomization.Appearance = Array.Empty<AppearanceItem>());
			}
			ParentData parents = customization.Parents;
			NAPI.Player.SetPlayerHeadBlend(player, new HeadBlend
			{
				ShapeFirst = (byte)parents.Mother,
				ShapeSecond = (byte)parents.Father,
				ShapeThird = 0,
				SkinFirst = (byte)parents.Mother,
				SkinSecond = (byte)parents.Father,
				SkinThird = 0,
				ShapeMix = parents.Similarity,
				SkinMix = parents.SkinSimilarity,
				ThirdMix = 0f
			});
			int num = customization.Features.Length;
			if (num > 20)
			{
				num = 20;
			}
			for (int i = 0; i < num; i++)
			{
				if (TryValidateFaceFeature(i, customization.Features[i]))
				{
					NAPI.Player.SetPlayerFaceFeature(player, i, customization.Features[i]);
				}
			}
			int num2 = customization.Appearance.Length;
			if (num2 > 13)
			{
				num2 = 13;
			}
			for (int j = 0; j < num2; j++)
			{
				if (TryBuildHeadOverlay(customization.Appearance, j, 100, out var overlay))
				{
					NAPI.Player.SetPlayerHeadOverlay(player, j, overlay);
				}
			}
			NAPI.Player.SetPlayerEyeColor(player, (byte)customization.EyeColor);
		}
		catch (Exception ex)
		{
			Log.Write("ApplyCharacterFace Exception: " + ex.ToString());
		}
	}

	public static async Task SaveCharacter(ServerBD db, ExtPlayer player, int uuid, bool UpdateCreate = false)
	{
		try
		{
			if (player == null)
			{
				return;
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null || !sessionData.CreatorData.Inside || sessionData.CreatorData.IsCreate)
			{
				PlayerCustomization customization = player.GetCustomization();
				if (customization != null)
				{
					StripUnknownTattoos(customization.Tattoos);
					StripUnknownBarber(customization);
					await SaveCharacter(db, Capture(player, uuid, UpdateCreate));
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("SaveCharacter Exception: " + ex.ToString());
		}
	}

	public static CustomizationSaveSnapshot Capture(ExtPlayer player, int uuid, bool updateCreate = false)
	{
		SessionData sessionData = player.GetSessionData();
		PlayerCustomization customization = player.GetCustomization();
		if (customization == null || (sessionData != null && sessionData.CreatorData.Inside && !sessionData.CreatorData.IsCreate))
		{
			return new CustomizationSaveSnapshot
			{
				Uuid = uuid,
				Skip = true
			};
		}
		return Capture(customization, uuid, updateCreate);
	}

	public static CustomizationSaveSnapshot Capture(PlayerCustomization custom, int uuid, bool updateCreate = false)
	{
		StripUnknownTattoos(custom.Tattoos);
		StripUnknownBarber(custom);
		return new CustomizationSaveSnapshot
		{
			Uuid = uuid,
			Gender = (sbyte)custom.Gender,
			Parents = JsonConvert.SerializeObject(custom.Parents),
			Features = JsonConvert.SerializeObject(custom.Features),
			Appearance = JsonConvert.SerializeObject(custom.Appearance),
			Hair = JsonConvert.SerializeObject(custom.Hair),
			EyeColor = custom.EyeColor,
			Tattoos = JsonConvert.SerializeObject(custom.Tattoos),
			UpdateCreate = updateCreate
		};
	}

	public static async Task SaveCharacter(ServerBD db, CustomizationSaveSnapshot snapshot)
	{
		try
		{
			if (snapshot == null || snapshot.Skip)
			{
				return;
			}
			IUpdatable<Customizations> source = db.Customization.Where((Customizations v) => v.Uuid == snapshot.Uuid).AsUpdatable();
			source = source.Set((Customizations c) => c.Gender, snapshot.Gender).Set((Customizations c) => c.Parents, snapshot.Parents).Set((Customizations c) => c.Features, snapshot.Features)
				.Set((Customizations c) => c.Appearance, snapshot.Appearance)
				.Set((Customizations c) => c.Hair, snapshot.Hair)
				.Set((Customizations c) => c.Eyec, snapshot.EyeColor)
				.Set((Customizations c) => c.Tattoos, snapshot.Tattoos);
			if (snapshot.UpdateCreate)
			{
				source = source.Set((Expression<Func<Customizations, sbyte>>)((Customizations c) => c.Iscreated), (sbyte)1);
			}
			if (await LinqToDBAsyncCompatibility.UpdateScopedAsync(source) > 0 || await LinqToDBAsyncCompatibility.AnyAsync(db.Customization, (Customizations v) => v.Uuid == snapshot.Uuid))
			{
				return;
			}
			int num = 0;
			try
			{
				await db.InsertAsync(new Customizations
				{
					Uuid = snapshot.Uuid,
					Gender = snapshot.Gender,
					Parents = snapshot.Parents,
					Features = snapshot.Features,
					Appearance = snapshot.Appearance,
					Hair = snapshot.Hair,
					Tattoos = snapshot.Tattoos,
					Eyec = snapshot.EyeColor,
					Iscreated = 1
				}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
				Log.Write($"SaveCharacter INSERT uuid={snapshot.Uuid} iscreated=1");
			}
			catch (Exception ex) when (MySqlDuplicateKey.Is(ex))
			{
				num = 1;
			}
			if (num == 1)
			{
				await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Customization.Where((Customizations v) => v.Uuid == snapshot.Uuid).Set((Customizations c) => c.Gender, snapshot.Gender).Set((Customizations c) => c.Parents, snapshot.Parents)
					.Set((Customizations c) => c.Features, snapshot.Features)
					.Set((Customizations c) => c.Appearance, snapshot.Appearance)
					.Set((Customizations c) => c.Hair, snapshot.Hair)
					.Set((Customizations c) => c.Eyec, snapshot.EyeColor)
					.Set((Customizations c) => c.Tattoos, snapshot.Tattoos)
					.Set((Expression<Func<Customizations, sbyte>>)((Customizations c) => c.Iscreated), (sbyte)1));
			}
		}
		catch (Exception ex2)
		{
			Log.Write("SaveCharacter Exception: " + ex2.ToString());
			throw;
		}
	}

	public static void InsertCustomization(ExtPlayer player)
	{
		try
		{
			if (player.GetSessionData() == null)
			{
				return;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return;
			}
			PlayerCustomization customization = player.GetCustomization();
			if (customization != null)
			{
				sbyte gender = (sbyte)customization.Gender;
				string parents = JsonConvert.SerializeObject(customization.Parents);
				string features = JsonConvert.SerializeObject(customization.Features);
				string appearance = JsonConvert.SerializeObject(customization.Appearance);
				string hair = JsonConvert.SerializeObject(customization.Hair);
				string tattoos = JsonConvert.SerializeObject(customization.Tattoos);
				int eyeColor = customization.EyeColor;
				int uuid = characterData.UUID;
				if (Trigger.SetDefaultTask(async (CancellationToken ct) =>
				{
					_ = 2;
					try
					{
						await using ServerBD db = ServerDb.OpenMain();
						try
						{
							await db.InsertAsync(new Customizations
							{
								Uuid = uuid,
								Gender = gender,
								Parents = parents,
								Features = features,
								Appearance = appearance,
								Hair = hair,
								Tattoos = tattoos,
								Eyec = eyeColor,
								Iscreated = 1
							}, null, null, null, null, TableOptions.NotSet, SqlExecutionScope.CurrentToken);
							Log.Write($"InsertCustomization INSERT uuid={uuid}");
						}
						catch (Exception ex2) when (MySqlDuplicateKey.Is(ex2))
						{
							await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Customization.Where((Customizations v) => v.Uuid == uuid).Set((Customizations c) => c.Gender, gender).Set((Customizations c) => c.Parents, parents)
								.Set((Customizations c) => c.Features, features)
								.Set((Customizations c) => c.Appearance, appearance)
								.Set((Customizations c) => c.Hair, hair)
								.Set((Customizations c) => c.Tattoos, tattoos)
								.Set((Customizations c) => c.Eyec, eyeColor)
								.Set((Expression<Func<Customizations, sbyte>>)((Customizations c) => c.Iscreated), (sbyte)1));
							Log.Write($"InsertCustomization UPDATE uuid={uuid} (duplicate)");
						}
					}
					catch (Exception e)
					{
						NeptuneEvo.Debugs.Repository.Exception(e);
					}
				}, -1, default, 0, TaskQueueWorkPolicy.ExecuteAll, "InsertCustomization", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1515) != TaskQueueAdmitResult.Accepted)
				{
					Log.Write("Customization admit rejected");
				}
			}
			else
			{
				Log.Write($"InsertCustomization skip: GetCustomization=null uuid={characterData.UUID}", nLog.Type.Warn);
			}
		}
		catch (Exception ex)
		{
			Log.Write("CreateCharacter Exception: " + ex.ToString());
		}
	}

	public static async Task RepairIsCreatedFlags(ServerBD db)
	{
		try
		{
			int num = await LinqToDBAsyncCompatibility.UpdateScopedAsync(db.Customization.Where((Customizations c) => c.Iscreated == 0 && c.Parents != null && c.Parents != "" && c.Features != null && c.Features != "").Set((Expression<Func<Customizations, sbyte>>)((Customizations c) => c.Iscreated), (sbyte)1));
			if (num > 0)
			{
				Log.Write($"RepairIsCreatedFlags: repaired {num} rows");
			}
		}
		catch (Exception arg)
		{
			Log.Write($"RepairIsCreatedFlags Exception: {arg}");
		}
	}

	public static bool SendToCreator(ExtPlayer player)
	{
		try
		{
			if (!Trigger.IsOnMainThread)
			{
				return Trigger.RunOnMainThreadAsync(() => SendToCreator(player), "SendToCreator", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1595).ConfigureAwait(continueOnCapturedContext: false).GetAwaiter()
					.GetResult();
			}
			SessionData sessionData = player.GetSessionData();
			if (sessionData == null)
			{
				return false;
			}
			CharacterData characterData = player.GetCharacterData();
			if (characterData == null)
			{
				return false;
			}
			if (sessionData.CreatorData.Inside)
			{
				return false;
			}
			Log.Write($"SendToCreator uuid={characterData.UUID} name={characterData.FirstName}_{characterData.LastName}");
			return CreatorManager.SendCreator(player, isFirst: false);
		}
		catch (Exception ex)
		{
			Log.Write("SendToCreator Exception: " + ex.ToString());
		}
		return false;
	}

	public static void ApplyMaskFace(ExtPlayer player)
	{
		try
		{
			if (!player.IsCharacterData())
			{
				return;
			}
			PlayerCustomization customization = player.GetCustomization();
			if (customization == null)
			{
				return;
			}
			ParentData parents = customization.Parents;
			if (parents == null)
			{
				return;
			}
			HeadBlend headblend = new HeadBlend
			{
				ShapeFirst = (byte)parents.Mother,
				ShapeSecond = (byte)parents.Father,
				ShapeThird = 0,
				SkinFirst = (byte)parents.Mother,
				SkinSecond = (byte)parents.Father,
				SkinThird = 0,
				ShapeMix = 0f,
				SkinMix = parents.SkinSimilarity,
				ThirdMix = 0f
			};
			NAPI.Player.SetPlayerHeadBlend(player, headblend);
			NAPI.Player.SetPlayerFaceFeature(player, 0, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 2, 1f);
			NAPI.Player.SetPlayerFaceFeature(player, 9, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 10, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 13, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 14, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 15, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 16, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 17, -1f);
			NAPI.Player.SetPlayerFaceFeature(player, 18, 1f);
			for (int i = 0; i < customization.Appearance.Count(); i++)
			{
				if (i != 2 && i != 10)
				{
					HeadOverlay headOverlay = new HeadOverlay
					{
						Index = byte.MaxValue,
						Opacity = 0f,
						SecondaryColor = 100
					};
					NAPI.Player.SetPlayerHeadOverlay(player, i, headOverlay);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Write("ApplyMaskFace Exception: " + ex.ToString());
		}
	}

	[CustomEvent("CreateCharacter")]
	public void onCreateCharacter(ExtPlayer player, int slot, string firstName, string lastName, bool gender, int father, int mother, float similarity, float skinSimilarity, string featur, string appearance, string hairAndColor, string clothes)
	{
		if (!InboundArgs.CreateCharacterArgs.TryParse(new object[12]
		{
			slot, firstName, lastName, gender, father, mother, similarity, skinSimilarity, featur, appearance,
			hairAndColor, clothes
		}, out var dto, out var _))
		{
			CreatorManager.AppearanceInputError(player, "Не удалось прочитать данные персонажа", legacy: true);
			return;
		}
		slot = dto.A0;
		firstName = dto.A1;
		lastName = dto.A2;
		gender = dto.A3;
		father = dto.A4;
		mother = dto.A5;
		similarity = dto.A6;
		skinSimilarity = dto.A7;
		featur = dto.A8;
		appearance = dto.A9;
		hairAndColor = dto.A10;
		clothes = dto.A11;
		AccountData accountData = player.GetAccountData();
		SessionData sessionData = player.GetSessionData();
		CharacterData characterData = player.GetCharacterData();
		if (accountData == null || sessionData == null)
		{
			return;
		}
		int sourcePlayerId = player.Value;
		int sourceGeneration = sessionData.SessionGeneration;
		CreatorData sourceCreator = sessionData.CreatorData;
		bool isChangingFlow = sourceCreator.Changed;
		CharacterData sourceCharacter = characterData;
		string sourceCustomization = (isChangingFlow ? JsonConvert.SerializeObject(player.GetCustomization()) : null);
		string sourceTattoos = (isChangingFlow ? JsonConvert.SerializeObject(sourceCreator.Tattoos) : null);
		CreatorManager.AppearanceSaveContext appearanceSave = (isChangingFlow ? CreatorManager.BeginAppearanceSave(player, legacy: true) : null);
		if (isChangingFlow && appearanceSave == null)
		{
			return;
		}
		Func<ExtPlayer, CancellationToken, Task> createTask = async (ExtPlayer queuedPlayer, CancellationToken ct) =>
		{
			bool appearanceSubmitted = false;
			try
			{
				if ((object)queuedPlayer == player && player.AccountData == accountData && player.SessionData == sessionData && player.CharacterData == sourceCharacter && sessionData.CreatorData == sourceCreator && sessionData.IsConnect && sessionData.SessionGeneration == sourceGeneration && slot >= 0 && slot < accountData.Chars.Count)
				{
					bool isChanging = isChangingFlow;
					PlayerCustomization custom = (isChanging ? (JsonConvert.DeserializeObject<PlayerCustomization>(sourceCustomization ?? "null") ?? new PlayerCustomization()) : new PlayerCustomization());
					if (!isChanging && (accountData.Chars[slot] > 0 || accountData.Chars[slot] == -2))
					{
						Trigger.SetMainTask(() =>
						{
							ClientEvents.client_characters_create_error(player, "Слот занят");
						}, "onCreateCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1756);
					}
					else if (custom != null && father >= 0 && father <= 45 && mother >= 0 && mother <= 45 && float.IsFinite(similarity) && float.IsFinite(skinSimilarity) && !(similarity < 0f) && !(similarity > 1f) && !(skinSimilarity < 0f) && !(skinSimilarity > 1f) && (!isChanging || characterData != null) && player.SessionData == sessionData && player.AccountData == accountData && player.CharacterData == characterData && sessionData.IsConnect && sessionData.SessionGeneration == sourceGeneration)
					{
						bool genderChanged = !isChanging || characterData.Gender != gender;
						custom.Gender = ((!gender) ? 1 : 0);
						PlayerCustomization playerCustomization = custom;
						ParentData? obj = playerCustomization.Parents ?? (playerCustomization.Parents = new ParentData(0, 0, 1f, 1f));
						obj.Father = father;
						obj.Mother = mother;
						obj.Similarity = similarity;
						obj.SkinSimilarity = skinSimilarity;
						float[] array = JsonConvert.DeserializeObject<float[]>(featur);
						if (array != null && array.Length == 20 && !array.Any((float value) => !float.IsFinite(value)))
						{
							custom.Features = array;
							AppearanceItem[] array2 = JsonConvert.DeserializeObject<AppearanceItem[]>(appearance);
							if (array2 != null && array2.Length >= 10 && array2.Length <= 13 && !array2.Any((AppearanceItem value) => value == null || !float.IsFinite(value.Opacity)))
							{
								custom.Appearance = array2;
								playerCustomization = custom;
								HairData hairData = playerCustomization.Hair ?? (playerCustomization.Hair = new HairData(0, 0, 0));
								int[] array3 = JsonConvert.DeserializeObject<int[]>(hairAndColor);
								if (array3 != null && array3.Length == 9)
								{
									for (int num = 0; num < array3.Length; num++)
									{
										switch (num)
										{
										case 0:
											hairData.Hair = array3[num];
											break;
										case 1:
											hairData.Color = array3[num];
											break;
										case 2:
											hairData.HighlightColor = array3[num];
											break;
										case 3:
											custom.Appearance[3].Color = array3[num];
											break;
										case 4:
											custom.Appearance[1].Color = array3[num];
											break;
										case 5:
											custom.EyeColor = array3[num];
											break;
										case 6:
											custom.Appearance[7].Color = array3[num];
											break;
										case 7:
											custom.Appearance[5].Color = array3[num];
											break;
										case 8:
											custom.Appearance[2].Color = array3[num];
											break;
										}
									}
									if (!genderChanged & isChanging)
									{
										custom.Tattoos = JsonConvert.DeserializeObject<Dictionary<int, List<Tattoo>>>(sourceTattoos ?? "{}") ?? new Dictionary<int, List<Tattoo>>();
									}
									if (isChanging)
									{
										Dictionary<int, string> clothes2 = CreatorManager.BuildAppearanceClothes(JsonConvert.DeserializeObject<ComponentVariation[]>(clothes), gender);
										appearanceSubmitted = true;
										await CreatorManager.CompleteAppearanceSaveAsync(appearanceSave, custom, clothes2, ct).ConfigureAwait(continueOnCapturedContext: false);
									}
									else
									{
										if (!isChanging)
										{
											int result = await NeptuneEvo.Character.Create.Repository.Create(player, firstName, lastName, slot, custom, sessionData, accountData, sourceCharacter, ct).ConfigureAwait(continueOnCapturedContext: false);
											if (result == -1)
											{
												return;
											}
											characterData = await Trigger.RunOnMainThreadAsync(() =>
											{
												if (Trigger.TryResolvePlayer(sourcePlayerId, sourceGeneration, requireGeneration: true, out ExtPlayer player2) && (object)player2 == player && player2.SessionData == sessionData && player2.AccountData == accountData && sessionData.CreatorData == sourceCreator)
												{
													CharacterData? characterData2 = player2.CharacterData;
													if (characterData2 != null && characterData2.UUID == result)
													{
														return player2.CharacterData;
													}
												}
												return (CharacterData)null;
											}, ct, "onCreateCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1878).ConfigureAwait(continueOnCapturedContext: false);
											if (characterData == null)
											{
												return;
											}
										}
										if (characterData != null)
										{
											int playerId = player.Value;
											int gen = sourceGeneration;
											if (await Trigger.RunOnMainThreadAsync(() =>
											{
												if (!Trigger.TryResolvePlayer(playerId, gen, requireGeneration: true, out ExtPlayer live) || (object)live != player || live.SessionData != sessionData || live.AccountData != accountData || live.CharacterData != characterData || live.Customization != custom || sessionData.CreatorData != sourceCreator)
												{
													return false;
												}
												ClientEvents.client_charStore_Gender(live, gender);
												live.SetDefaultSkin();
												SessionData sessionData2 = live.GetSessionData();
												CharacterData liveCharacterData = live.GetCharacterData();
												if (sessionData2 == null || liveCharacterData == null)
												{
													return false;
												}
												ApplyGenderClothes();
												ClientEvents.client_charcreate_close(live);
												if (!isChanging)
												{
													sessionData2.LoggedIn = true;
													Main.HelloText(live);
													Trigger.SendToAdmins(1, LangFunc.GetText(LangType.Ru, DataName.NewChar, live.Name, live.Value), 0);
													ClientEvents.client_OnOpenHelpMenu(live);
													liveCharacterData.CurPosition = liveCharacterData.SpawnPos;
												}
												else
												{
													liveCharacterData.SpawnPos = new Vector3(-1039.687, -2741.4824, 20.169268);
													liveCharacterData.CurPosition = liveCharacterData.SpawnPos;
												}
												sessionData.CreatorData = new CreatorData();
												Main.ClientEvent_Spawn(live, "last");
												return true;
												void ApplyGenderClothes()
												{
													if (!isChanging | genderChanged)
													{
														ComponentVariation[] array4 = JsonConvert.DeserializeObject<ComponentVariation[]>(clothes);
														if (array4 != null && array4.Length >= 4)
														{
															ConcurrentDictionary<int, ClothesData> concurrentDictionary = ClothesComponents.ClothesComponentData[gender][ClothesComponent.Tops];
															if (array4[0].Drawable != -1)
															{
																NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, 0, $"{array4[0].Drawable}_{array4[0].Texture}_{liveCharacterData.Gender}");
															}
															if (array4[1].Drawable != -1 && concurrentDictionary.ContainsKey(array4[1].Drawable))
															{
																if (ClothesComponents.IsTopDown(concurrentDictionary[array4[1].Drawable]))
																{
																	NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, 6, $"{array4[1].Drawable}_{array4[1].Texture}_{liveCharacterData.Gender}");
																}
																else
																{
																	NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, 5, $"{array4[1].Drawable}_{array4[1].Texture}_{liveCharacterData.Gender}");
																}
															}
															if (array4[2].Drawable != -1)
															{
																NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, 9, $"{array4[2].Drawable}_{array4[2].Texture}_{liveCharacterData.Gender}");
															}
															if (array4[3].Drawable != -1)
															{
																NeptuneEvo.Chars.Repository.ChangeAccessoriesItem(live, 13, $"{array4[3].Drawable}_{array4[3].Texture}_{liveCharacterData.Gender}");
															}
														}
													}
												}
											}, ct, "onCreateCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1890).ConfigureAwait(continueOnCapturedContext: false))
											{
											}
										}
									}
								}
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("ClientEvent_saveCharacter Task Exception: " + ex.ToString());
			}
			finally
			{
				if (appearanceSave != null && !appearanceSubmitted)
				{
					CreatorManager.RejectAppearanceSave(appearanceSave, "Не удалось сохранить внешность. Попробуйте ещё раз.");
				}
			}
		};
		if (((appearanceSave != null) ? Trigger.SetDurabilityTask((CancellationToken token) => createTask(player, token), "appearance:" + appearanceSave.OperationId, sourcePlayerId, default, 0, TaskQueueWorkPolicy.MustRun, "onCreateCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1974) : Trigger.SetPlayerDefaultTask(player, createTask, sessionData.LifecycleToken, 0, TaskQueueWorkPolicy.ExecuteAll, "onCreateCharacter", "C:\\Users\\Fensy\\Desktop\\Server\\work\\dotnet_source\\NeptuneEvo\\Core\\Customization.cs", 1976)) != TaskQueueAdmitResult.Accepted)
		{
			if (appearanceSave != null)
			{
				CreatorManager.RejectAppearanceSave(appearanceSave, "Сервис перегружен, попробуйте ещё раз");
			}
			else
			{
				Notify.Send(player, NotifyType.Error, NotifyPosition.BottomCenter, "Сервис перегружен, попробуйте ещё раз", 3000);
			}
		}
	}
}
