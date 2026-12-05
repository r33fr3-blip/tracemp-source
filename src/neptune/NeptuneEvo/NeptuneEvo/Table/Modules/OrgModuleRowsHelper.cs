using System;
using System.Collections.Generic;
using NeptuneEvo.Organizations.Models;

namespace NeptuneEvo.Table.Modules;

public static class OrgModuleRowsHelper
{
	public static List<object> GetOrgModuleRows(string module, OrganizationData organizationData)
	{
		return module switch
		{
			"database" => new List<object>
			{
				new
				{
					note = "Поиск через базу данных"
				}
			}, 
			"calls" => new List<object>(), 
			"fines" => new List<object>(), 
			"bonuses" => BonusesHelper.GetOrgRows(organizationData), 
			"cameras" => new List<object>
			{
				new
				{
					title = "Камера офиса",
					subtitle = "Активна"
				}
			}, 
			"deliveries" => new List<object>
			{
				new
				{
					item = "Материалы",
					count = organizationData.Materials.ToString(),
					status = "На складе",
					date = DateTime.Now.ToString("dd.MM.yyyy")
				}
			}, 
			"news" => NewsHelper.BuildBoardRows(organizationData.BoardsList), 
			"laws" => LawsHelper.GetRows(), 
			"taxation" => TaxationHelper.GetRows(), 
			"financing" => new List<object>
			{
				new
				{
					org = organizationData.Name,
					sum = organizationData.Money,
					comment = "Баланс семьи",
					date = DateTime.Now.ToString("dd.MM.yyyy")
				}
			}, 
			"dispatcher" => new List<object>(), 
			_ => new List<object>
			{
				new { module }
			}, 
		};
	}
}
