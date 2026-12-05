using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using NeptuneEvo.Character.Models;
using NeptuneEvo.Fractions.SupplyRequests;
using NeptuneEvo.Table.Models.Payloads;
using Newtonsoft.Json;

namespace NeptuneEvo.Utils;

public static class ModulePayloadParser
{
	public static bool TryParse<T>(string json, [NotNullWhen(true)] out T? result, out string? error) where T : class, new()
	{
		result = null;
		error = null;
		if (string.IsNullOrWhiteSpace(json) || json == "{}")
		{
			result = new T();
			return Validate(result, out error);
		}
		try
		{
			Dictionary<string, object> dictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
			if (dictionary == null)
			{
				error = "invalid_json";
				return false;
			}
			result = MapDictionary<T>(dictionary);
			return Validate(result, out error);
		}
		catch (Exception)
		{
			error = "invalid_json";
			return false;
		}
	}

	private static T MapDictionary<T>(Dictionary<string, object> dict) where T : class, new()
	{
		if (typeof(T) == typeof(DatabaseSetWantedPayload))
		{
			return (T)(object)new DatabaseSetWantedPayload
			{
				Uid = DictionaryPayload.GetStringTrimmed(dict, "uid", DictionaryPayload.GetStringTrimmed(dict, "login")),
				Level = DictionaryPayload.GetInt32(dict, "level", 1),
				Reason = DictionaryPayload.GetStringTrimmed(dict, "reason"),
				Query = DictionaryPayload.GetStringTrimmed(dict, "query")
			};
		}
		if (typeof(T) == typeof(DatabaseRemoveRecordPayload))
		{
			return (T)(object)new DatabaseRemoveRecordPayload
			{
				Uid = DictionaryPayload.GetStringTrimmed(dict, "uid", DictionaryPayload.GetStringTrimmed(dict, "login")),
				RecordId = DictionaryPayload.GetStringTrimmed(dict, "recordId", DictionaryPayload.GetStringTrimmed(dict, "id", DictionaryPayload.GetStringTrimmed(dict, "autoId"))),
				Tab = DictionaryPayload.GetStringTrimmed(dict, "tab", DictionaryPayload.GetStringTrimmed(dict, "type", "record"))
			};
		}
		if (typeof(T) == typeof(BonusesPayAllPayload))
		{
			return (T)(object)new BonusesPayAllPayload
			{
				Sum = DictionaryPayload.GetInt64(dict, "sum", 0L),
				Comment = DictionaryPayload.GetStringTrimmed(dict, "comment", "Премия")
			};
		}
		if (typeof(T) == typeof(BalanceActionPayload))
		{
			return (T)(object)new BalanceActionPayload
			{
				Type = DictionaryPayload.GetStringTrimmed(dict, "type"),
				Amount = DictionaryPayload.GetInt64(dict, "amount", DictionaryPayload.GetInt64(dict, "sum", 0L)),
				Comment = DictionaryPayload.GetStringTrimmed(dict, "comment")
			};
		}
		if (typeof(T) == typeof(FinancingGivePayload))
		{
			return (T)(object)new FinancingGivePayload
			{
				Uid = DictionaryPayload.GetStringTrimmed(dict, "uid"),
				Sum = DictionaryPayload.GetInt64(dict, "sum", 0L),
				Comment = DictionaryPayload.GetStringTrimmed(dict, "comment", "Финансирование"),
				FracId = DictionaryPayload.GetInt32(dict, "fracId")
			};
		}
		if (typeof(T) == typeof(DatabaseTrackingPayload))
		{
			return (T)(object)new DatabaseTrackingPayload
			{
				Uid = DictionaryPayload.GetStringTrimmed(dict, "uid", DictionaryPayload.GetStringTrimmed(dict, "login", DictionaryPayload.GetStringTrimmed(dict, "query"))),
				Query = DictionaryPayload.GetStringTrimmed(dict, "query"),
				Login = DictionaryPayload.GetStringTrimmed(dict, "login")
			};
		}
		if (typeof(T) == typeof(GovNewsPayload))
		{
			return (T)(object)new GovNewsPayload
			{
				Id = DictionaryPayload.GetInt32(dict, "id"),
				Title = DictionaryPayload.GetStringTrimmed(dict, "title"),
				Text = DictionaryPayload.GetStringTrimmed(dict, "text")
			};
		}
		if (typeof(T) == typeof(CaptureMapActionPayload))
		{
			return (T)(object)new CaptureMapActionPayload
			{
				ZoneId = DictionaryPayload.GetInt32(dict, "zoneId", DictionaryPayload.GetInt32(dict, "zone", DictionaryPayload.GetInt32(dict, "id"))),
				Hour = DictionaryPayload.GetInt32(dict, "hour"),
				Sum = DictionaryPayload.GetInt64(dict, "sum", 0L),
				FracId = DictionaryPayload.GetInt32(dict, "fracId"),
				NotificationId = DictionaryPayload.GetInt32(dict, "notificationId"),
				CaptureId = DictionaryPayload.GetInt32(dict, "captureId", DictionaryPayload.GetInt32(dict, "id"))
			};
		}
		if (typeof(T) == typeof(PerkSwapReputationPayload))
		{
			return (T)(object)new PerkSwapReputationPayload
			{
				Amount = DictionaryPayload.GetInt32(dict, "amount")
			};
		}
		if (typeof(T) == typeof(BankModulePayload))
		{
			return (T)(object)new BankModulePayload
			{
				Operation = DictionaryPayload.GetStringTrimmed(dict, "operation", DictionaryPayload.GetStringTrimmed(dict, "type")),
				Sum = DictionaryPayload.GetInt64(dict, "sum", DictionaryPayload.GetInt64(dict, "amount", 0L)),
				Target = DictionaryPayload.GetStringTrimmed(dict, "target"),
				CardType = DictionaryPayload.GetInt32(dict, "cardType")
			};
		}
		if (typeof(T) == typeof(GovDeliveryPayload))
		{
			return (T)(object)new GovDeliveryPayload
			{
				Item = DictionaryPayload.GetStringTrimmed(dict, "item", "—"),
				Count = DictionaryPayload.GetStringTrimmed(dict, "count", "1")
			};
		}
		int result;
		int result2;
		if (typeof(T) == typeof(GovSupplyRequestCreatePayload))
		{
			return (T)(object)new GovSupplyRequestCreatePayload
			{
				RequestId = (int.TryParse(DictionaryPayload.GetStringTrimmed(dict, "requestId", DictionaryPayload.GetStringTrimmed(dict, "id", "0")), out result) ? result : (-1)),
				MaterialAmount = (int.TryParse(DictionaryPayload.GetStringTrimmed(dict, "materialAmount", DictionaryPayload.GetStringTrimmed(dict, "amount")), out result2) ? result2 : 0),
				MaterialType = DictionaryPayload.GetStringTrimmed(dict, "materialType", "weapon")
			};
		}
		if (typeof(T) == typeof(GovSupplyRequestApprovePayload))
		{
			return (T)(object)new GovSupplyRequestApprovePayload
			{
				RequestId = DictionaryPayload.GetInt32(dict, "requestId", DictionaryPayload.GetInt32(dict, "id")),
				ScheduledAt = DictionaryPayload.GetStringTrimmed(dict, "scheduledAt", DictionaryPayload.GetStringTrimmed(dict, "time"))
			};
		}
		if (typeof(T) == typeof(GovSupplyRequestRejectPayload))
		{
			return (T)(object)new GovSupplyRequestRejectPayload
			{
				RequestId = DictionaryPayload.GetInt32(dict, "requestId", DictionaryPayload.GetInt32(dict, "id")),
				Reason = DictionaryPayload.GetStringTrimmed(dict, "reason")
			};
		}
		if (typeof(T) == typeof(GovSupplyRequestCancelPayload))
		{
			return (T)(object)new GovSupplyRequestCancelPayload
			{
				RequestId = DictionaryPayload.GetInt32(dict, "requestId", DictionaryPayload.GetInt32(dict, "id"))
			};
		}
		if (typeof(T) == typeof(GovDispatcherPayload))
		{
			return (T)(object)new GovDispatcherPayload
			{
				Address = DictionaryPayload.GetStringTrimmed(dict, "address", "—"),
				Description = DictionaryPayload.GetStringTrimmed(dict, "description", "—")
			};
		}
		if (typeof(T) == typeof(GovDispatcherAcceptPayload))
		{
			return (T)(object)new GovDispatcherAcceptPayload
			{
				LogId = DictionaryPayload.GetInt32(dict, "logId", DictionaryPayload.GetInt32(dict, "id")),
				CallId = DictionaryPayload.GetInt32(dict, "callId"),
				Id = DictionaryPayload.GetInt32(dict, "id")
			};
		}
		object value;
		bool result3;
		if (typeof(T) == typeof(GovAdvertisementPayload))
		{
			return (T)(object)new GovAdvertisementPayload
			{
				Id = DictionaryPayload.GetInt32(dict, "id"),
				Enabled = ((dict.TryGetValue("enabled", out value) && bool.TryParse(value?.ToString(), out result3)) ? new bool?(result3) : ((bool?)null)),
				Reason = DictionaryPayload.GetStringTrimmed(dict, "reason"),
				Text = DictionaryPayload.GetStringTrimmed(dict, "text")
			};
		}
		if (typeof(T) == typeof(GovLawPayload))
		{
			return (T)(object)new GovLawPayload
			{
				LogId = DictionaryPayload.GetInt32(dict, "logId", DictionaryPayload.GetInt32(dict, "id"))
			};
		}
		if (typeof(T) == typeof(GovLawArticlePayload))
		{
			return (T)(object)new GovLawArticlePayload
			{
				Id = DictionaryPayload.GetInt32(dict, "id"),
				Article = DictionaryPayload.GetStringTrimmed(dict, "article"),
				Description = DictionaryPayload.GetStringTrimmed(dict, "description"),
				Fine = DictionaryPayload.GetInt32(dict, "fine")
			};
		}
		if (typeof(T) == typeof(GovDispatcherCodePayload))
		{
			return (T)(object)new GovDispatcherCodePayload
			{
				Id = DictionaryPayload.GetInt32(dict, "id"),
				Code = DictionaryPayload.GetStringTrimmed(dict, "code"),
				Description = DictionaryPayload.GetStringTrimmed(dict, "description")
			};
		}
		if (typeof(T) == typeof(GovCameraSectorPayload))
		{
			int @int = DictionaryPayload.GetInt32(dict, "sectorId", DictionaryPayload.GetInt32(dict, "id"));
			return (T)(object)new GovCameraSectorPayload
			{
				SectorId = ((@int > 0) ? ((uint)@int) : 0u)
			};
		}
		if (typeof(T) == typeof(GovTreasuryMoneyPayload))
		{
			return (T)(object)new GovTreasuryMoneyPayload
			{
				Amount = DictionaryPayload.GetInt64(dict, "amount", DictionaryPayload.GetInt64(dict, "sum", 0L))
			};
		}
		if (typeof(T) == typeof(GovFuelLimitPayload))
		{
			return (T)(object)new GovFuelLimitPayload
			{
				FracId = DictionaryPayload.GetInt32(dict, "fracId"),
				Limit = DictionaryPayload.GetInt32(dict, "limit")
			};
		}
		if (typeof(T) == typeof(FinesTicketCarPayload))
		{
			return (T)(object)new FinesTicketCarPayload
			{
				Number = DictionaryPayload.GetStringTrimmed(dict, "number", DictionaryPayload.GetStringTrimmed(dict, "plate")),
				Plate = DictionaryPayload.GetStringTrimmed(dict, "plate"),
				Reason = DictionaryPayload.GetStringTrimmed(dict, "reason"),
				Sum = DictionaryPayload.GetInt32(dict, "sum", 5000),
				Query = DictionaryPayload.GetStringTrimmed(dict, "query")
			};
		}
		if (typeof(T) == typeof(StoreLogFilterPayload))
		{
			int int2 = DictionaryPayload.GetInt32(dict, "pageNumber", DictionaryPayload.GetInt32(dict, "page", 1));
			return (T)(object)new StoreLogFilterPayload
			{
				Author = DictionaryPayload.GetStringTrimmed(dict, "author"),
				Action = DictionaryPayload.GetStringTrimmed(dict, "action"),
				Date = DictionaryPayload.GetStringTrimmed(dict, "date"),
				Query = DictionaryPayload.GetStringTrimmed(dict, "query"),
				Type = DictionaryPayload.GetStringTrimmed(dict, "type"),
				PageNumber = ((int2 < 1) ? 1 : int2),
				PageSize = DictionaryPayload.GetInt32(dict, "pageSize", 50),
				Sort = DictionaryPayload.GetStringTrimmed(dict, "sort"),
				Page = DictionaryPayload.GetInt32(dict, "page")
			};
		}
		return new T();
	}

	private static bool Validate<T>(T payload, out string? error) where T : class
	{
		error = null;
		if (!(payload is DatabaseSetWantedPayload databaseSetWantedPayload))
		{
			if (!(payload is DatabaseRemoveRecordPayload databaseRemoveRecordPayload))
			{
				if (!(payload is BonusesPayAllPayload bonusesPayAllPayload))
				{
					if (!(payload is BalanceActionPayload balanceActionPayload))
					{
						if (!(payload is FinancingGivePayload financingGivePayload))
						{
							if (!(payload is DatabaseTrackingPayload databaseTrackingPayload))
							{
								if (!(payload is GovNewsPayload govNewsPayload))
								{
									if (!(payload is GovAdvertisementPayload govAdvertisementPayload))
									{
										if (!(payload is GovDispatcherAcceptPayload govDispatcherAcceptPayload))
										{
											if (!(payload is GovLawPayload govLawPayload))
											{
												if (!(payload is GovLawArticlePayload govLawArticlePayload))
												{
													if (!(payload is GovDispatcherCodePayload govDispatcherCodePayload))
													{
														if (!(payload is GovCameraSectorPayload govCameraSectorPayload))
														{
															if (!(payload is GovTreasuryMoneyPayload govTreasuryMoneyPayload))
															{
																if (!(payload is GovFuelLimitPayload govFuelLimitPayload))
																{
																	if (!(payload is GovSupplyRequestCreatePayload govSupplyRequestCreatePayload))
																	{
																		if (!(payload is GovSupplyRequestApprovePayload govSupplyRequestApprovePayload))
																		{
																			if (!(payload is GovSupplyRequestRejectPayload govSupplyRequestRejectPayload))
																			{
																				if (!(payload is GovSupplyRequestCancelPayload govSupplyRequestCancelPayload))
																				{
																					if (!(payload is FinesTicketCarPayload finesTicketCarPayload))
																					{
																						if (payload is StoreLogFilterPayload storeLogFilterPayload)
																						{
																							if (storeLogFilterPayload.PageNumber < 1)
																							{
																								storeLogFilterPayload.PageNumber = 1;
																							}
																							if (storeLogFilterPayload.PageSize < 1)
																							{
																								storeLogFilterPayload.PageSize = 50;
																							}
																							return true;
																						}
																						return true;
																					}
																					if (string.IsNullOrWhiteSpace(finesTicketCarPayload.Number) && string.IsNullOrWhiteSpace(finesTicketCarPayload.Plate) && string.IsNullOrWhiteSpace(finesTicketCarPayload.Query))
																					{
																						error = "number_required";
																						return false;
																					}
																					finesTicketCarPayload.Sum = Math.Clamp(finesTicketCarPayload.Sum, 0, int.MaxValue);
																					if (finesTicketCarPayload.Sum < 1)
																					{
																						finesTicketCarPayload.Sum = 5000;
																					}
																					return true;
																				}
																				if (govSupplyRequestCancelPayload.RequestId < 1)
																				{
																					error = "request_id_invalid";
																					return false;
																				}
																				return true;
																			}
																			if (govSupplyRequestRejectPayload.RequestId < 1)
																			{
																				error = "request_id_invalid";
																				return false;
																			}
																			return true;
																		}
																		if (govSupplyRequestApprovePayload.RequestId < 1)
																		{
																			error = "approve_invalid";
																			return false;
																		}
																		return true;
																	}
																	govSupplyRequestCreatePayload.MaterialType = MaterialSupplyRules.NormalizeType(govSupplyRequestCreatePayload.MaterialType);
																	if (!MaterialSupplyRules.IsType(govSupplyRequestCreatePayload.MaterialType))
																	{
																		error = "material_type_invalid";
																		return false;
																	}
																	if (govSupplyRequestCreatePayload.RequestId < 0 || (govSupplyRequestCreatePayload.RequestId == 0 && !MaterialSupplyRules.IsValidAmount(govSupplyRequestCreatePayload.MaterialAmount)))
																	{
																		error = "amount_invalid";
																		return false;
																	}
																	return true;
																}
																if (govFuelLimitPayload.FracId < 1 || govFuelLimitPayload.Limit < 0)
																{
																	error = "fuel_limit_invalid";
																	return false;
																}
																return true;
															}
															if (govTreasuryMoneyPayload.Amount < 1)
															{
																error = "amount_invalid";
																return false;
															}
															return true;
														}
														if (govCameraSectorPayload.SectorId == 0)
														{
															error = "sector_id_invalid";
															return false;
														}
														return true;
													}
													if (string.IsNullOrWhiteSpace(govDispatcherCodePayload.Code) || govDispatcherCodePayload.Code.Length > 16)
													{
														error = "code_invalid";
														return false;
													}
													if (string.IsNullOrWhiteSpace(govDispatcherCodePayload.Description) || govDispatcherCodePayload.Description.Length < 2)
													{
														error = "description_invalid";
														return false;
													}
													return true;
												}
												if (string.IsNullOrWhiteSpace(govLawArticlePayload.Article) || govLawArticlePayload.Article.Length > 16)
												{
													error = "article_invalid";
													return false;
												}
												if (string.IsNullOrWhiteSpace(govLawArticlePayload.Description) || govLawArticlePayload.Description.Length < 2 || govLawArticlePayload.Description.Length > 256)
												{
													error = "description_invalid";
													return false;
												}
												if (govLawArticlePayload.Fine < 0 || govLawArticlePayload.Fine > 999999999)
												{
													error = "fine_invalid";
													return false;
												}
												return true;
											}
											if (govLawPayload.LogId < 1)
											{
												error = "log_id_invalid";
												return false;
											}
											return true;
										}
										if (govDispatcherAcceptPayload.CallId < 1 && govDispatcherAcceptPayload.LogId < 1 && govDispatcherAcceptPayload.Id < 1)
										{
											error = "call_id_invalid";
											return false;
										}
										return true;
									}
									if (govAdvertisementPayload.Id < 1 && !govAdvertisementPayload.Enabled.HasValue)
									{
										error = "id_invalid";
										return false;
									}
									return true;
								}
								if (govNewsPayload.Id < 1 && (govNewsPayload.Title == null || govNewsPayload.Title.Length < 2 || govNewsPayload.Text == null || govNewsPayload.Text.Length < 2))
								{
									error = "news_invalid";
									return false;
								}
								return true;
							}
							if (string.IsNullOrWhiteSpace(databaseTrackingPayload.Uid))
							{
								error = "uid_required";
								return false;
							}
							return true;
						}
						if (financingGivePayload.Sum < 1)
						{
							error = "sum_invalid";
							return false;
						}
						return true;
					}
					if (balanceActionPayload.Amount < 1)
					{
						error = "amount_invalid";
						return false;
					}
					if (balanceActionPayload.Type != "replenish" && balanceActionPayload.Type != "withdraw")
					{
						error = "type_invalid";
						return false;
					}
					return true;
				}
				if (bonusesPayAllPayload.Sum < 1)
				{
					error = "sum_invalid";
					return false;
				}
				if (string.IsNullOrWhiteSpace(bonusesPayAllPayload.Comment) || bonusesPayAllPayload.Comment.Length < 2 || bonusesPayAllPayload.Comment.Length > 45)
				{
					error = "comment_invalid";
					return false;
				}
				return true;
			}
			if (!int.TryParse(databaseRemoveRecordPayload.Uid, out var _))
			{
				error = "uid_invalid";
				return false;
			}
			if (string.IsNullOrWhiteSpace(databaseRemoveRecordPayload.Tab))
			{
				databaseRemoveRecordPayload.Tab = "record";
			}
			return true;
		}
		if (string.IsNullOrWhiteSpace(databaseSetWantedPayload.Uid) && string.IsNullOrWhiteSpace(databaseSetWantedPayload.Query))
		{
			error = "uid_required";
			return false;
		}
		if (!WantedLevel.IsValidLevel(databaseSetWantedPayload.Level))
		{
			error = "wanted_level_range";
			return false;
		}
		if (databaseSetWantedPayload.Level > 0 && string.IsNullOrWhiteSpace(databaseSetWantedPayload.Reason))
		{
			databaseSetWantedPayload.Reason = "Розыск через iPad";
		}
		return true;
	}
}
