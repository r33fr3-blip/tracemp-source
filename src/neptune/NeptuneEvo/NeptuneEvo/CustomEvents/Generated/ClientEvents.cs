using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.CustomEvents.Generated;

public static class ClientEvents
{
	public static void AddRadio(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "AddRadio", a0);
	}

	public static void BlipsHijacking(ExtPlayer player, bool? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "BlipsHijacking", a0, a1, a2, a3);
	}

	public static void CUFFED(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "CUFFED", a0);
	}

	public static void CheckMyVList(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "CheckMyVList");
	}

	public static void Client_LockBreak_Close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "Client:LockBreak:Close");
	}

	public static void Client_LockBreak_Open(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "Client:LockBreak:Open");
	}

	public static void CloseJobStatsInfo(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "CloseJobStatsInfo", a0);
	}

	public static void CreatorCamera(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "CreatorCamera");
	}

	public static void DateTime(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "DateTime", a0);
	}

	public static void DeathTimer(ExtPlayer player, int? a0 = null, long? a1 = null, long? a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "DeathTimer", a0, a1, a2, a3);
	}

	public static void EndEvent(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "EndEvent");
	}

	public static void ExpUP(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "ExpUP");
	}

	public static void JobStatsInfo(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "JobStatsInfo", a0);
	}

	public static void LeaveRadio(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "LeaveRadio");
	}

	public static void MutePlayer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "MutePlayer", a0);
	}

	public static void MutedMePlayer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "MutedMePlayer", a0);
	}

	public static void OffShowTextPostavka(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "OffShowTextPostavka");
	}

	public static void OffShowTextVzlom(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "OffShowTextVzlom");
	}

	public static void OfficeAllPropLoad(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "OfficeAllPropLoad", a0, a1, a2, a3, a4);
	}

	public static void OfficePropLoad(ExtPlayer player, int? a0 = null, string a1 = null, int? a2 = null, bool? a3 = null, bool? a4 = null)
	{
		Trigger.ClientEvent(player, "OfficePropLoad", a0, a1, a2, a3, a4);
	}

	public static void PlayAnimToKeyInRange(Vector3 pos, float range, object a0 = null, bool? a1 = null, string a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "PlayAnimToKey", a0, a1, a2);
	}

	public static void Player_SetWalkStyleInRange(Vector3 pos, float range)
	{
		Trigger.ClientEventInRange(pos, range, "Player_SetWalkStyle");
	}

	public static void RemoveRadio(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "RemoveRadio", a0);
	}

	public static void SetINVISIBLE(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "SetINVISIBLE", a0);
	}

	public static void SetSafeNearby(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "SetSafeNearby", a0);
	}

	public static void SetWeather(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "SetWeather", a0, a1, a2);
	}

	public static void SetWeatherCMD(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "SetWeatherCMD", a0);
	}

	public static void SetWeatherCMDForAll(object a0 = null)
	{
		Trigger.ClientEventForAll("SetWeatherCMD", a0);
	}

	public static void SetWeatherForAll(int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEventForAll("SetWeather", a0, a1, a2);
	}

	public static void ShowTextPostavka(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "ShowTextPostavka");
	}

	public static void ShowTextVzlom(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "ShowTextVzlom");
	}

	public static void StartDangerButtonSound_client(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "StartDangerButtonSound_client", a0);
	}

	public static void StartPushVehicle_client(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "StartPushVehicle_client", a0);
	}

	public static void StartRadio(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "StartRadio", a0);
	}

	public static void UpdateTime(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "UpdateTime");
	}

	public static void VehStream_SetLockStatusInRange(Vector3 pos, float range)
	{
		Trigger.ClientEventInRange(pos, range, "VehStream_SetLockStatus");
	}

	public static void VehStream_SetSirenSoundInDimension(uint dim, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInDimension(dim, "VehStream_SetSirenSound", a0, a1);
	}

	public static void VehStream_SetVehicleHeadLightColor(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "VehStream_SetVehicleHeadLightColor");
	}

	public static void VehStream_SetVehicleIndicatorLightsInRange(Vector3 pos, float range)
	{
		Trigger.ClientEventInRange(pos, range, "VehStream_SetVehicleIndicatorLights");
	}

	public static void VehicleEnterToggle(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "VehicleEnterToggle", a0);
	}

	public static void admin_tpWaypoint_result(ExtPlayer player, int? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "admin.tpWaypoint.result", a0, a1);
	}

	public static void admin_worldFly_snap(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "admin.worldFly.snap", a0, a1, a2, a3);
	}

	public static void adminreport_ticket_json(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "adminreport_ticket_json", a0);
	}

	public static void airdrop_hackStatus(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "airdrop_hackStatus", a0);
	}

	public static void airdrop_updateTeamsInfo(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "airdrop.updateTeamsInfo", a0);
	}

	public static void airsoft_lobbyMenuHandler(ExtPlayer player, object a0 = null, string a1 = null, object a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "airsoft_lobbyMenuHandler", a0, a1, a2, a3);
	}

	public static void airsoft_setWaitingRespawn(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "airsoft_setWaitingRespawn", a0);
	}

	public static void airsoft_updateAirsoftLobbyValue(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "airsoft_updateAirsoftLobbyValue", a0);
	}

	public static void airsoft_updateAreaLimit(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "airsoft_updateAreaLimit", a0, a1, a2, a3, a4);
	}

	public static void airsoft_updateLobbyList_client(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "airsoft_updateLobbyList_client", a0, a1);
	}

	public static void airsoft_updateStats_client(ExtPlayer player, object a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "airsoft_updateStats_client", a0, a1, a2);
	}

	public static void alarm(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "alarm", a0, a1);
	}

	public static void alarmForAll(object a0 = null, object a1 = null)
	{
		Trigger.ClientEventForAll("alarm", a0, a1);
	}

	public static void animFlag(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "animFlag", a0);
	}

	public static void attachObjectInRange(Vector3 pos, float range, object a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "attachObject", a0);
	}

	public static void authcodestep(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "authcodestep", a0);
	}

	public static void binoculars_start(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "binoculars.start");
	}

	public static void binoculars_stop(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "binoculars.stop");
	}

	public static void blockMove(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "blockMove", a0);
	}

	public static void bsearchOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "bsearchOpen", a0);
	}

	public static void cache_hideProgressBar(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "cache.hideProgressBar");
	}

	public static void cache_showProgressBar(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "cache.showProgressBar", a0);
	}

	public static void changeBlipAlpha(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "changeBlipAlpha", a0, a1);
	}

	public static void check_stream(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "check.stream");
	}

	public static void clearBanner(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "clearBanner");
	}

	public static void clearBusinessBlipExtras(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "clearBusinessBlipExtras");
	}

	public static void clearCacheSpritesForAll()
	{
		Trigger.ClientEventForAll("clearCacheSprites");
	}

	public static void clearGarageBlipExtras(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "clearGarageBlipExtras");
	}

	public static void clearPostavkaSpritesForAll()
	{
		Trigger.ClientEventForAll("clearPostavkaSprites");
	}

	public static void clearVehicleWanted(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "clearVehicleWanted", a0);
	}

	public static void clearprophereForAll(float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEventForAll("clearprophere", a0, a1, a2, a3, a4);
	}

	public static void clientSyncHandle(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "clientSyncHandle", a0);
	}

	public static void client_AirDrop_isZone(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.AirDrop.isZone", a0);
	}

	public static void client_AuthTotpBack(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client:AuthTotpBack");
	}

	public static void client_Hud_CoinsTime(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client::Hud:CoinsTime", a0);
	}

	public static void client_HummerWars_active(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.HummerWars.active", a0);
	}

	public static void client_HummerWars_activeForAll(object a0 = null)
	{
		Trigger.ClientEventForAll("client.HummerWars.active", a0);
	}

	public static void client_OnOpenHelpMenu(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client:OnOpenHelpMenu");
	}

	public static void client_SetVehicleCustomization(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.SetVehicleCustomization", a0, a1);
	}

	public static void client_SetVehicleCustomizationInRange(Vector3 pos, float range, object a0 = null, string a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.SetVehicleCustomization", a0, a1);
	}

	public static void client_accountStore_Email(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.Email", a0);
	}

	public static void client_accountStore_Ga(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.Ga", a0);
	}

	public static void client_accountStore_RubleCoins(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.RubleCoins", a0);
	}

	public static void client_accountStore_TraceCoins(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.TraceCoins", a0);
	}

	public static void client_accountStore_TwoFactorEnabled(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.TwoFactorEnabled", a0);
	}

	public static void client_accountStore_currencyReceipt(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.currencyReceipt", a0, a1, a2);
	}

	public static void client_accountStore_otherStatsData(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.accountStore.otherStatsData", a0);
	}

	public static void client_activityWar_open(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.activityWar.open", a0, a1, a2);
	}

	public static void client_activityWar_setCaptured(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.activityWar.setCaptured", a0);
	}

	public static void client_activityWar_start(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, int? a4 = null, double? a5 = null, object a6 = null, bool? a7 = null)
	{
		Trigger.ClientEvent(player, "client.activityWar.start", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_activityWar_stopForAll(int? a0 = null)
	{
		Trigger.ClientEventForAll("client.activityWar.stop", a0);
	}

	public static void client_addEffect_Alco(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client::addEffect:Alco");
	}

	public static void client_addEffect_hud(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client::addEffect:hud", a0, a1);
	}

	public static void client_addHit(ExtPlayer player, string a0 = null, int? a1 = null, int? a2 = null, bool? a3 = null, bool? a4 = null, bool? a5 = null)
	{
		Trigger.ClientEvent(player, "client.addHit", a0, a1, a2, a3, a4, a5);
	}

	public static void client_admin_acRuleSaveResult(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.admin.acRuleSaveResult", a0, a1);
	}

	public static void client_admin_acRules(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.admin.acRules", a0);
	}

	public static void client_admin_supplySettings(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.admin.supplySettings", a0, a1, a2);
	}

	public static void client_advert_add(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.advert.add", a0);
	}

	public static void client_advert_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.advert.init", a0);
	}

	public static void client_advert_logs(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.advert.logs", a0);
	}

	public static void client_advert_open(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.advert.open");
	}

	public static void client_advert_remove(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.advert.remove", a0);
	}

	public static void client_advert_stats(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.advert.stats");
	}

	public static void client_advert_update(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.advert.update", a0, a1);
	}

	public static void client_agps_request(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.agps.request", a0);
	}

	public static void client_airdropZone_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "client.airdropZone.create", a0, a1, a2, a3, a4, a5);
	}

	public static void client_animationStore_animBind(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.animationStore.animBind", a0);
	}

	public static void client_animation_isPlayer(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.animation.isPlayer");
	}

	public static void client_anticheat_tac_debugToggle(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.anticheat.tac.debugToggle");
	}

	public static void client_anticheat_tac_markLegit(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.anticheat.tac.markLegit", a0);
	}

	public static void client_anticheat_tac_skinExpected(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.anticheat.tac.skinExpected", a0);
	}

	public static void client_anticheat_tac_vitalSync(ExtPlayer player, int? a0 = null, int? a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "client.anticheat.tac.vitalSync", a0, a1, a2);
	}

	public static void client_anticheat_tac_weaponBlacklist(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.anticheat.tac.weaponBlacklist", a0);
	}

	public static void client_armorskins_catalog(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.armorskins.catalog", a0);
	}

	public static void client_atm_manage_update(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.atm.manage.update", a0);
	}

	public static void client_atm_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.atm.open", a0);
	}

	public static void client_atm_set_data(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.atm.set_data", a0);
	}

	public static void client_atm_set_page(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.atm.set_page", a0);
	}

	public static void client_atm_set_property_pick(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.atm.set_property_pick", a0, a1);
	}

	public static void client_atm_set_transaction(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.atm.set_transaction", a0, a1);
	}

	public static void client_auth(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.auth", a0);
	}

	public static void client_auth_codeRequired(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.auth.codeRequired");
	}

	public static void client_auth_emailFixRequired(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.auth.emailFixRequired");
	}

	public static void client_auth_totpRequired(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.auth.totpRequired");
	}

	public static void client_autoshop_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.autoshop.buyUnlock");
	}

	public static void client_ban(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.ban", a0);
	}

	public static void client_bankSystem_set_data(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.bankSystem.set_data", a0);
	}

	public static void client_bankSystem_show(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.bankSystem.show", a0, a1);
	}

	public static void client_battlepass_buyExpPackSuccess(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.battlepass.buyExpPackSuccess");
	}

	public static void client_battlepass_buyKingStartSuccess(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.battlepass.buyKingStartSuccess");
	}

	public static void client_battlepass_buyPremiumSuccess(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.battlepass.buyPremiumSuccess");
	}

	public static void client_battlepass_buyPremiumTierSuccess(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.buyPremiumTierSuccess", a0);
	}

	public static void client_battlepass_fail(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.battlepass.fail");
	}

	public static void client_battlepass_missionComplite(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.missionComplite", a0, a1);
	}

	public static void client_battlepass_show(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, string a4 = null, object a5 = null, string a6 = null, string a7 = null, object a8 = null, object a9 = null, object a10 = null, object a11 = null, object a12 = null, object a13 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.show", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13);
	}

	public static void client_battlepass_takeSuccess(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.takeSuccess", a0, a1);
	}

	public static void client_battlepass_updateLvlAndExp(ExtPlayer player, int? a0 = null, int? a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.updateLvlAndExp", a0, a1, a2);
	}

	public static void client_battlepass_updateTasks(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.battlepass.updateTasks", a0, a1);
	}

	public static void client_blackjack_DealerTurnOverCardInRange(Vector3 pos, float range, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.DealerTurnOverCard", a0, a1);
	}

	public static void client_blackjack_ExitBtn(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.ExitBtn", a0);
	}

	public static void client_blackjack_GiveCardInRange(Vector3 pos, float range, int? a0 = null, object a1 = null, int? a2 = null, object a3 = null, object a4 = null, object a5 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.GiveCard", a0, a1, a2, a3, a4, a5);
	}

	public static void client_blackjack_PlaceBetChipInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null, double? a2 = null, bool? a3 = null, bool? a4 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.PlaceBetChip", a0, a1, a2, a3, a4);
	}

	public static void client_blackjack_PlayDealerAnim(ExtPlayer player, int? a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.PlayDealerAnim", a0, a1, a2);
	}

	public static void client_blackjack_PlayDealerAnimInRange(Vector3 pos, float range, int? a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.PlayDealerAnim", a0, a1, a2);
	}

	public static void client_blackjack_PlayDealerSpeech(ExtPlayer player, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.PlayDealerSpeech", a0, a1);
	}

	public static void client_blackjack_PlayDealerSpeechInRange(Vector3 pos, float range, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.PlayDealerSpeech", a0, a1);
	}

	public static void client_blackjack_RetrieveCards(ExtPlayer player, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.RetrieveCards", a0, a1);
	}

	public static void client_blackjack_RetrieveCardsInRange(Vector3 pos, float range, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.RetrieveCards", a0, a1);
	}

	public static void client_blackjack_SplitHandInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.blackjack.SplitHand", a0, a1, a2);
	}

	public static void client_blackjack_SyncTimer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.SyncTimer", a0);
	}

	public static void client_blackjack_betWin(ExtPlayer player, double? a0 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.betWin", a0);
	}

	public static void client_blackjack_character_occupy_place(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.character_occupy_place", a0, a1, a2, a3);
	}

	public static void client_blackjack_isBtn(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.blackjack.isBtn", a0, a1);
	}

	public static void client_blackjack_successLeave(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.blackjack.successLeave");
	}

	public static void client_blipZone_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.blipZone.remove");
	}

	public static void client_blipZone_removeForAll()
	{
		Trigger.ClientEventForAll("client.blipZone.remove");
	}

	public static void client_buildermenu_start(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.buildermenu.start", a0);
	}

	public static void client_businessInfo_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.businessInfo.open", a0);
	}

	public static void client_caches_mapData(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.caches.mapData", a0, a1);
	}

	public static void client_captureMapActionUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.captureMapActionUnlock");
	}

	public static void client_captureMapReload(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.captureMapReload");
	}

	public static void client_cctv_domeDebug(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.domeDebug", a0);
	}

	public static void client_cctv_installCancel(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.installCancel");
	}

	public static void client_cctv_installDone(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.installDone");
	}

	public static void client_cctv_installStart(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.installStart", a0, a1, a2, a3, a4);
	}

	public static void client_cctv_powerCutStart(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.powerCutStart", a0, a1, a2, a3, a4);
	}

	public static void client_cctv_sabotageClear(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotageClear");
	}

	public static void client_cctv_sabotageClose(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotageClose");
	}

	public static void client_cctv_sabotageOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotageOpen", a0);
	}

	public static void client_cctv_sabotagePartnerClose(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotagePartnerClose");
	}

	public static void client_cctv_sabotagePartnerOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotagePartnerOpen", a0);
	}

	public static void client_cctv_sabotagePhase(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotagePhase", a0, a1);
	}

	public static void client_cctv_sabotagePhaseEnd(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotagePhaseEnd");
	}

	public static void client_cctv_sabotageSignal(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sabotageSignal", a0);
	}

	public static void client_cctv_sectorState(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sectorState", a0);
	}

	public static void client_cctv_sectorStates(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.sectorStates", a0);
	}

	public static void client_cctv_shootPhaseStart(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, float? a5 = null, float? a6 = null, int? a7 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.shootPhaseStart", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_cctv_wireFail(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.wireFail", a0);
	}

	public static void client_cctv_wireRoundOk(ExtPlayer player, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.wireRoundOk", a0, a1);
	}

	public static void client_cctv_wireShock(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.cctv.wireShock", a0);
	}

	public static void client_charStore_BankMoney(ExtPlayer player, double? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.BankMoney", a0);
	}

	public static void client_charStore_EXP(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.EXP", a0);
	}

	public static void client_charStore_Gender(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.Gender", a0);
	}

	public static void client_charStore_LVL(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.LVL", a0);
	}

	public static void client_charStore_Money(ExtPlayer player, double? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.Money", a0);
	}

	public static void client_charStore_Premium(ExtPlayer player, int? a0 = null, object a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.Premium", a0, a1, a2);
	}

	public static void client_charStore_Sim(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.Sim", a0);
	}

	public static void client_charStore_Wanted(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.Wanted", a0);
	}

	public static void client_charStore_WorkID(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.charStore.WorkID", a0);
	}

	public static void client_character_accountIsSession(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.character.accountIsSession", a0);
	}

	public static void client_character_canceldelete(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.character.canceldelete", a0);
	}

	public static void client_character_delete(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.character.delete", a0, a1);
	}

	public static void client_character_deleteSuccess(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.character.deleteSuccess", a0);
	}

	public static void client_characters_create_error(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.characters.create.error", a0, a1);
	}

	public static void client_charcreate_close(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.charcreate.close", a0);
	}

	public static void client_chiprepair_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.chiprepair.close");
	}

	public static void client_chiprepair_start(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.chiprepair.start", a0);
	}

	public static void client_closeAll(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.closeAll");
	}

	public static void client_clothesEditor_data(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.clothesEditor.data", a0, a1);
	}

	public static void client_clothesEditor_open(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.clothesEditor.open");
	}

	public static void client_clothes_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.clothes.buyUnlock");
	}

	public static void client_clothes_cartClear(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.clothes.cartClear");
	}

	public static void client_clothes_catalogChanged(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.clothes.catalogChanged", a0);
	}

	public static void client_clothes_dictionary(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.clothes.dictionary", a0, a1, a2, a3);
	}

	public static void client_clothes_setComponentVariation(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.clothes.setComponentVariation", a0, a1, a2, a3);
	}

	public static void client_clothes_shopPrices(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.clothes.shopPrices", a0, a1);
	}

	public static void client_club_result(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.club.result");
	}

	public static void client_combatRestricted(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "client.combatRestricted", a0);
	}

	public static void client_combat_hit(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null, bool? a3 = null, bool? a4 = null, bool? a5 = null, bool? a6 = null)
	{
		Trigger.ClientEvent(player, "client.combat.hit", a0, a1, a2, a3, a4, a5, a6);
	}

	public static void client_connect_progress(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.connect.progress", a0, a1);
	}

	public static void client_container_openMenu(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.container.openMenu", a0);
	}

	public static void client_containers_create(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.containers.create", a0);
	}

	public static void client_containers_menu_betUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.containers.menu.betUnlock");
	}

	public static void client_containers_menu_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.containers.menu.close");
	}

	public static void client_containers_menu_open(ExtPlayer player, string a0 = null, string a1 = null, double? a2 = null, string a3 = null, string a4 = null)
	{
		Trigger.ClientEvent(player, "client.containers.menu.open", a0, a1, a2, a3, a4);
	}

	public static void client_containers_menu_updateToPlayers(ExtPlayer[] players, string a0 = null, string a1 = null)
	{
		Trigger.ClientEventToPlayers(players, "client.containers.menu.update", a0, a1);
	}

	public static void client_containers_stateInRange(Vector3 pos, float range, int? a0 = null, bool? a1 = null, double? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.containers.state", a0, a1, a2);
	}

	public static void client_creator_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.creator.close");
	}

	public static void client_creator_open(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.creator.open", a0, a1, a2, a3);
	}

	public static void client_creator_saveResult(ExtPlayer player, bool? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.creator.saveResult", a0, a1);
	}

	public static void client_custom_open(ExtPlayer player, object a0 = null, double? a1 = null, string a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEvent(player, "client.custom.open", a0, a1, a2, a3, a4);
	}

	public static void client_custom_repairSync(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.custom.repairSync", a0, a1);
	}

	public static void client_custom_updatecomponents(ExtPlayer player, string a0 = null, object a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.custom.updatecomponents", a0, a1, a2);
	}

	public static void client_damageResist_set(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.damageResist.set", a0);
	}

	public static void client_deathScreen_state(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.deathScreen.state", a0);
	}

	public static void client_death_downed(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.death.downed", a0);
	}

	public static void client_death_hospitalTransition(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.death.hospitalTransition", a0);
	}

	public static void client_death_revive(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.death.revive", a0);
	}

	public static void client_death_reviveProgress(ExtPlayer player, int? a0 = null, long? a1 = null, long? a2 = null, int? a3 = null, bool? a4 = null, string a5 = null)
	{
		Trigger.ClientEvent(player, "client.death.reviveProgress", a0, a1, a2, a3, a4, a5);
	}

	public static void client_delivery_gangzone_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.delivery.gangzone.create", a0, a1, a2, a3, a4);
	}

	public static void client_delivery_gangzone_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.delivery.gangzone.remove");
	}

	public static void client_demorgan(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.demorgan", a0);
	}

	public static void client_demorgan_toiletStop(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.demorgan.toiletStop");
	}

	public static void client_device_request(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.device.request", a0, a1);
	}

	public static void client_docs(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.docs", a0, a1);
	}

	public static void client_donate_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.donate.buyUnlock");
	}

	public static void client_donate_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.donate.close");
	}

	public static void client_donate_init(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.donate.init", a0, a1, a2);
	}

	public static void client_donate_roulette_initCase(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.donate.roulette.initCase", a0);
	}

	public static void client_dron_init(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "client.dron.init", a0, a1, a2);
	}

	public static void client_drone_bind(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.bind", a0);
	}

	public static void client_drone_explodeInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.drone.explode", a0, a1, a2);
	}

	public static void client_drone_forceCleanup(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.forceCleanup", a0);
	}

	public static void client_drone_forceCleanupInRange(Vector3 pos, float range, int? a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.drone.forceCleanup", a0);
	}

	public static void client_drone_held(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.held", a0);
	}

	public static void client_drone_jammer_zones(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.jammer.zones", a0);
	}

	public static void client_drone_scanner_clear(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.drone.scanner.clear");
	}

	public static void client_drone_scanner_markersToPlayers(ExtPlayer[] players, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEventToPlayers(players, "client.drone.scanner.markers", a0, a1);
	}

	public static void client_drone_toggle(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.toggle", a0);
	}

	public static void client_drone_type(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.drone.type", a0);
	}

	public static void client_drugWithdrawal_set(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.drugWithdrawal.set", a0);
	}

	public static void client_editor_sit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.editor.sit");
	}

	public static void client_editor_start(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.editor.start", a0, a1, a2);
	}

	public static void client_elfQuestZone_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "client.elfQuestZone.create", a0, a1, a2, a3);
	}

	public static void client_elfQuestZone_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.elfQuestZone.remove");
	}

	public static void client_elfQuest_fadeOutElf(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.elfQuest.fadeOutElf", a0);
	}

	public static void client_elfQuest_initElf(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "client.elfQuest.initElf", a0, a1, a2, a3);
	}

	public static void client_elfQuest_stopTimer(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.elfQuest.stopTimer");
	}

	public static void client_elfQuest_updateProgress(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.elfQuest.updateProgress", a0, a1);
	}

	public static void client_elfQuest_updateTimer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.elfQuest.updateTimer", a0);
	}

	public static void client_entityGone(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.entityGone", a0, a1);
	}

	public static void client_eventToken_reissued(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.eventToken.reissued");
	}

	public static void client_events_confirming(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.events.confirming", a0, a1, a2);
	}

	public static void client_events_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.events.open", a0);
	}

	public static void client_everydayawards(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.everydayawards");
	}

	public static void client_exChange_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.exChange.close");
	}

	public static void client_exChange_open(ExtPlayer player, string a0 = null, bool? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.exChange.open", a0, a1, a2);
	}

	public static void client_exChange_update(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.exChange.update", a0);
	}

	public static void client_familyWarehouse_cargoOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.familyWarehouse.cargoOpen", a0);
	}

	public static void client_familyWarehouse_cargoResult(ExtPlayer player, string a0 = null, bool? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.familyWarehouse.cargoResult", a0, a1, a2);
	}

	public static void client_familyWarehouse_propertyOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.familyWarehouse.propertyOpen", a0);
	}

	public static void client_familyWarehouse_propertyResult(ExtPlayer player, bool? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.familyWarehouse.propertyResult", a0, a1);
	}

	public static void client_fight_create(ExtPlayer player, int? a0 = null, int? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "client.fight.create", a0, a1, a2, a3, a4, a5);
	}

	public static void client_fight_dell(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.fight.dell", a0);
	}

	public static void client_fishing_minigame_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.fishing.minigame.close");
	}

	public static void client_fishing_minigame_open(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.fishing.minigame.open", a0, a1);
	}

	public static void client_flycam(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.flycam");
	}

	public static void client_flycam_time(ExtPlayer player, float? a0 = null)
	{
		Trigger.ClientEvent(player, "client.flycam.time", a0);
	}

	public static void client_fortMaterials_radio(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.fortMaterials.radio", a0);
	}

	public static void client_fortMaterials_state(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.fortMaterials.state", a0);
	}

	public static void client_fpsync_updateInRange(Vector3 pos, float range, int? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.fpsync.update", a0, a1, a2);
	}

	public static void client_frac_main_balanceInit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.frac.main.balanceInit");
	}

	public static void client_frac_main_bizwarInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.bizwarInit", a0);
	}

	public static void client_frac_main_blacklistInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.blacklistInit", a0);
	}

	public static void client_frac_main_bonusesInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.bonusesInit", a0);
	}

	public static void client_frac_main_bonusesMassPreview(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.bonusesMassPreview", a0);
	}

	public static void client_frac_main_captureMapBeatMembers(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.captureMapBeatMembers", a0);
	}

	public static void client_frac_main_captureMapHistory(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.captureMapHistory", a0);
	}

	public static void client_frac_main_captureMapHistoryDetails(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.captureMapHistoryDetails", a0);
	}

	public static void client_frac_main_captureMapInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.captureMapInit", a0);
	}

	public static void client_frac_main_captureMapWarInfo(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.captureMapWarInfo", a0);
	}

	public static void client_frac_main_clothes(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.clothes", a0);
	}

	public static void client_frac_main_contractsInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.contractsInit", a0);
	}

	public static void client_frac_main_controlInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.controlInit", a0);
	}

	public static void client_frac_main_craftMatrixInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.craftMatrixInit", a0);
	}

	public static void client_frac_main_craftMemberMatrixInit(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.craftMemberMatrixInit", a0, a1);
	}

	public static void client_frac_main_databaseInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.databaseInit", a0);
	}

	public static void client_frac_main_databasePlayerInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.databasePlayerInit", a0);
	}

	public static void client_frac_main_deliveriesInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.deliveriesInit", a0);
	}

	public static void client_frac_main_departmentInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.departmentInit", a0);
	}

	public static void client_frac_main_departmentRankInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.departmentRankInit", a0);
	}

	public static void client_frac_main_departmentsInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.departmentsInit", a0);
	}

	public static void client_frac_main_finesInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.finesInit", a0);
	}

	public static void client_frac_main_gunStockMatrixInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.gunStockMatrixInit", a0);
	}

	public static void client_frac_main_gunStockMemberMatrixInit(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.gunStockMemberMatrixInit", a0, a1);
	}

	public static void client_frac_main_hubMeta(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.hubMeta", a0);
	}

	public static void client_frac_main_isCraft(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.isCraft", a0);
	}

	public static void client_frac_main_isGunStock(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.isGunStock", a0);
	}

	public static void client_frac_main_isStock(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.isStock", a0);
	}

	public static void client_frac_main_logs(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.logs", a0);
	}

	public static void client_frac_main_mainInit(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, string a3 = null, string a4 = null, string a5 = null, string a6 = null, string a7 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.mainInit", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_frac_main_members(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.members", a0, a1, a2);
	}

	public static void client_frac_main_membersData(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.membersData", a0, a1);
	}

	public static void client_frac_main_missions(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.missions", a0);
	}

	public static void client_frac_main_perkTreeInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.perkTreeInit", a0);
	}

	public static void client_frac_main_rankAccessInit(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.rankAccessInit", a0, a1);
	}

	public static void client_frac_main_setBoard(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.setBoard", a0);
	}

	public static void client_frac_main_setRanks(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.setRanks", a0);
	}

	public static void client_frac_main_stockMemberAccessInit(ExtPlayer player, object a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.stockMemberAccessInit", a0, a1, a2);
	}

	public static void client_frac_main_stockRankAccessInit(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.stockRankAccessInit", a0, a1);
	}

	public static void client_frac_main_storeInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.storeInit", a0);
	}

	public static void client_frac_main_tasks(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.tasks", a0);
	}

	public static void client_frac_main_updateMember(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.updateMember", a0);
	}

	public static void client_frac_main_vehicles(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.vehicles", a0, a1);
	}

	public static void client_frac_main_weaponKitInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.weaponKitInit", a0);
	}

	public static void client_frac_main_weaponsInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.main.weaponsInit", a0);
	}

	public static void client_frac_quickSets_result(ExtPlayer player, bool? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.frac.quickSets.result", a0, a1);
	}

	public static void client_frac_wardrobe_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.frac.wardrobe.open", a0);
	}

	public static void client_fractionNavigation(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.fractionNavigation", a0);
	}

	public static void client_fractionNavigationForAll(object a0 = null)
	{
		Trigger.ClientEventForAll("client.fractionNavigation", a0);
	}

	public static void client_fraction_craft_open(ExtPlayer player, int? a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.fraction.craft.open", a0, a1, a2);
	}

	public static void client_fraction_progress_data(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.fraction.progress.data", a0);
	}

	public static void client_fractions_crafting_open(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.fractions.crafting.open", a0, a1);
	}

	public static void client_fractions_crafting_result(ExtPlayer player, bool? a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.fractions.crafting.result", a0, a1, a2);
	}

	public static void client_fractions_flashEffect(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.fractions.flashEffect", a0);
	}

	public static void client_furniture_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.furniture.buyUnlock");
	}

	public static void client_furniture_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.furniture.open", a0);
	}

	public static void client_gas_station_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.gas-station.buyUnlock");
	}

	public static void client_gas_station_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.gas-station.close");
	}

	public static void client_gas_station_fill_petrol(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.gas-station.fill_petrol", a0);
	}

	public static void client_gas_station_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gas-station.open", a0);
	}

	public static void client_glassblower_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.glassblower.close");
	}

	public static void client_glassblower_start(ExtPlayer player, float? a0 = null)
	{
		Trigger.ClientEvent(player, "client.glassblower.start", a0);
	}

	public static void client_gta5devmenu_forbes_init(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.forbes.init", a0);
	}

	public static void client_gta5devmenu_security_changePasswordResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.security.changePasswordResult", a0);
	}

	public static void client_gta5devmenu_security_loginHistory(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.security.loginHistory", a0);
	}

	public static void client_gta5devmenu_security_totpBeginResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.security.totpBeginResult", a0);
	}

	public static void client_gta5devmenu_security_totpConfirmResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.security.totpConfirmResult", a0);
	}

	public static void client_gta5devmenu_security_totpDisableResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.security.totpDisableResult", a0);
	}

	public static void client_gta5devmenu_settings_init(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.gta5devmenu.settings.init", a0);
	}

	public static void client_gunshop_open(ExtPlayer player, string a0 = null, string a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.gunshop.open", a0, a1, a2);
	}

	public static void client_halloween_state(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.halloween.state", a0);
	}

	public static void client_halloween_waypoint(ExtPlayer player, float? a0 = null, float? a1 = null)
	{
		Trigger.ClientEvent(player, "client.halloween.waypoint", a0, a1);
	}

	public static void client_hardban(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.hardban", a0);
	}

	public static void client_helicrashZone_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.helicrashZone.create", a0, a1, a2, a3, a4);
	}

	public static void client_helicrashZone_createForAll(float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEventForAll("client.helicrashZone.create", a0, a1, a2, a3, a4);
	}

	public static void client_helicrashZone_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.helicrashZone.remove");
	}

	public static void client_helicrashZone_removeForAll()
	{
		Trigger.ClientEventForAll("client.helicrashZone.remove");
	}

	public static void client_horse_COUNTDOWN_SCREENInRange(Vector3 pos, float range)
	{
		Trigger.ClientEventInRange(pos, range, "client.horse.COUNTDOWN_SCREEN");
	}

	public static void client_horse_SHOW_HORSEInRange(Vector3 pos, float range, string a0 = null, int? a1 = null, string a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.horse.SHOW_HORSE", a0, a1, a2);
	}

	public static void client_horse_SHOW_RESULTSInRange(Vector3 pos, float range, string a0 = null, string a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.horse.SHOW_RESULTS", a0, a1);
	}

	public static void client_horse_SLOT(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.horse.SLOT", a0);
	}

	public static void client_horse_START_RACINGInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null, int? a2 = null, int? a3 = null, int? a4 = null, int? a5 = null, int? a6 = null, int? a7 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.horse.START_RACING", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_horse_START_TIMERInRange(Vector3 pos, float range, int? a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.horse.START_TIMER", a0);
	}

	public static void client_horse_TEARS_SLOT(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.horse.TEARS_SLOT");
	}

	public static void client_horse_isBtn(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.horse.isBtn", a0);
	}

	public static void client_houseinfo_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.houseinfo.close");
	}

	public static void client_houseinfo_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.houseinfo.open", a0);
	}

	public static void client_init(ExtPlayer player, int? a0 = null, object a1 = null, int? a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "client.init", a0, a1, a2, a3);
	}

	public static void client_initPet(ExtPlayer player, object a0 = null, int? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.initPet", a0, a1, a2);
	}

	public static void client_init_cef(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.init.cef", a0);
	}

	public static void client_interaction_dimReset(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.interaction.dimReset");
	}

	public static void client_inventory_Close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.inventory.Close");
	}

	public static void client_inventory_InitBackpack(ExtPlayer player, int? a0 = null, string a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.InitBackpack", a0, a1, a2);
	}

	public static void client_inventory_InitData(ExtPlayer player, string a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.InitData", a0, a1);
	}

	public static void client_inventory_InitOtherData(ExtPlayer player, int? a0 = null, string a1 = null, string a2 = null, int? a3 = null, string a4 = null, bool? a5 = null, bool? a6 = null, bool? a7 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.InitOtherData", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_inventory_InitOtherDataStock(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.InitOtherDataStock", a0);
	}

	public static void client_inventory_InitTradeData(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.InitTradeData", a0);
	}

	public static void client_inventory_Open(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.inventory.Open");
	}

	public static void client_inventory_SlotToPrice(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.SlotToPrice", a0);
	}

	public static void client_inventory_TradeUpdate(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.TradeUpdate", a0);
	}

	public static void client_inventory_UpdateSlot(ExtPlayer player, string a0 = null, int? a1 = null, string a2 = null, bool? a3 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.UpdateSlot", a0, a1, a2, a3);
	}

	public static void client_inventory_airHornEffect(ExtPlayer player, int? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.airHornEffect", a0, a1);
	}

	public static void client_inventory_airHornUse(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.airHornUse", a0);
	}

	public static void client_inventory_objecteditor(ExtPlayer player, int? a0 = null, string a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.objecteditor", a0, a1, a2);
	}

	public static void client_inventory_stats(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.stats", a0);
	}

	public static void client_inventory_tradeMoney(ExtPlayer player, string a0 = null, double? a1 = null)
	{
		Trigger.ClientEvent(player, "client.inventory.tradeMoney", a0, a1);
	}

	public static void client_ipad_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.ipad.close");
	}

	public static void client_ipad_openAdminStats(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.ipad.openAdminStats", a0);
	}

	public static void client_isArmor(ExtPlayer player, bool? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.isArmor", a0, a1);
	}

	public static void client_jobStockBlips_setDuty(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.jobStockBlips.setDuty", a0);
	}

	public static void client_kick(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.kick", a0);
	}

	public static void client_macroStore_flags(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.macroStore.flags", a0);
	}

	public static void client_macroStore_init(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.macroStore.init", a0, a1);
	}

	public static void client_marketPlace_adminDeleted(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.adminDeleted", a0, a1);
	}

	public static void client_marketPlace_auction_betUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.marketPlace.auction.betUnlock");
	}

	public static void client_marketPlace_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.marketPlace.buyUnlock");
	}

	public static void client_marketPlace_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.marketPlace.close");
	}

	public static void client_marketPlace_error(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.error", a0, a1);
	}

	public static void client_marketPlace_open(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.open", a0);
	}

	public static void client_marketPlace_resolve(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.resolve", a0, a1);
	}

	public static void client_marketPlace_resolveReportLot(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.resolveReportLot", a0);
	}

	public static void client_marketPlace_resolveReports(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.resolveReports", a0);
	}

	public static void client_marketPlace_setAdminStatus(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.setAdminStatus", a0);
	}

	public static void client_marketPlace_setItemsChunk(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.setItemsChunk", a0, a1, a2, a3, a4);
	}

	public static void client_marketPlace_setMarketPage(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.setMarketPage", a0);
	}

	public static void client_marketPlace_updateItem(ExtPlayer player, object a0 = null, int? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.marketPlace.updateItem", a0, a1, a2);
	}

	public static void client_matwar_fight_create(ExtPlayer player, int? a0 = null, int? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "client.matwar.fight.create", a0, a1, a2, a3, a4, a5);
	}

	public static void client_matwar_fight_dell(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.matwar.fight.dell", a0);
	}

	public static void client_metalworking_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.metalworking.close");
	}

	public static void client_metalworking_start(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.metalworking.start");
	}

	public static void client_needs_update(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.needs.update", a0, a1, a2);
	}

	public static void client_note_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.note.open", a0);
	}

	public static void client_open_parking(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.open.parking", a0);
	}

	public static void client_org_create_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.org.create.close");
	}

	public static void client_org_create_createFamilyResult(ExtPlayer player, bool? a0 = null, int? a1 = null, string a2 = null, string a3 = null)
	{
		Trigger.ClientEvent(player, "client.org.create.createFamilyResult", a0, a1, a2, a3);
	}

	public static void client_org_create_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.create.init", a0);
	}

	public static void client_org_main_accessGarageId(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.accessGarageId", a0);
	}

	public static void client_org_main_accessPumping(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.accessPumping", a0);
	}

	public static void client_org_main_balanceInit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.org.main.balanceInit");
	}

	public static void client_org_main_blacklistInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.blacklistInit", a0);
	}

	public static void client_org_main_bonusesInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.bonusesInit", a0);
	}

	public static void client_org_main_bonusesMassPreview(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.bonusesMassPreview", a0);
	}

	public static void client_org_main_captureMapBeatMembers(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapBeatMembers", a0);
	}

	public static void client_org_main_captureMapHistory(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapHistory", a0);
	}

	public static void client_org_main_captureMapHistoryDetails(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapHistoryDetails", a0);
	}

	public static void client_org_main_captureMapInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapInit", a0);
	}

	public static void client_org_main_captureMapSearchResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapSearchResult", a0);
	}

	public static void client_org_main_captureMapWarInfo(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.captureMapWarInfo", a0);
	}

	public static void client_org_main_contractsInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.contractsInit", a0);
	}

	public static void client_org_main_controlInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.controlInit", a0);
	}

	public static void client_org_main_craftMatrixInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.craftMatrixInit", a0);
	}

	public static void client_org_main_craftMemberMatrixInit(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.craftMemberMatrixInit", a0, a1);
	}

	public static void client_org_main_databaseInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.databaseInit", a0);
	}

	public static void client_org_main_databasePlayerInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.databasePlayerInit", a0);
	}

	public static void client_org_main_departmentInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.departmentInit", a0);
	}

	public static void client_org_main_departmentRankInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.departmentRankInit", a0);
	}

	public static void client_org_main_departmentsInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.departmentsInit", a0);
	}

	public static void client_org_main_dispatcherInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.dispatcherInit", a0);
	}

	public static void client_org_main_familyInfoInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.familyInfoInit", a0);
	}

	public static void client_org_main_familyLogo(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.familyLogo", a0);
	}

	public static void client_org_main_familyName(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.familyName", a0);
	}

	public static void client_org_main_financingInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.financingInit", a0);
	}

	public static void client_org_main_gunStockMatrixInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.gunStockMatrixInit", a0);
	}

	public static void client_org_main_gunStockMemberMatrixInit(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.gunStockMemberMatrixInit", a0, a1);
	}

	public static void client_org_main_hubMeta(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.hubMeta", a0);
	}

	public static void client_org_main_isCraft(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.isCraft", a0);
	}

	public static void client_org_main_isStock(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.isStock", a0);
	}

	public static void client_org_main_logs(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.logs", a0);
	}

	public static void client_org_main_mainInit(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, string a3 = null, string a4 = null, string a5 = null, string a6 = null, string a7 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.mainInit", a0, a1, a2, a3, a4, a5, a6, a7);
	}

	public static void client_org_main_members(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.members", a0, a1, a2);
	}

	public static void client_org_main_membersData(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.membersData", a0, a1);
	}

	public static void client_org_main_perkTreeInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.perkTreeInit", a0);
	}

	public static void client_org_main_rankAccessInit(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.rankAccessInit", a0, a1);
	}

	public static void client_org_main_setBoard(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.setBoard", a0);
	}

	public static void client_org_main_setRanks(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.setRanks", a0);
	}

	public static void client_org_main_setUpgrate(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.setUpgrate", a0);
	}

	public static void client_org_main_stockMemberAccessInit(ExtPlayer player, object a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.stockMemberAccessInit", a0, a1, a2);
	}

	public static void client_org_main_stockRankAccessInit(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.stockRankAccessInit", a0, a1);
	}

	public static void client_org_main_storeInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.storeInit", a0);
	}

	public static void client_org_main_updateMember(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.updateMember", a0);
	}

	public static void client_org_main_vehicles(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.vehicles", a0, a1);
	}

	public static void client_org_main_weaponKitInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.weaponKitInit", a0);
	}

	public static void client_org_main_weaponsInit(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.org.main.weaponsInit", a0);
	}

	public static void client_pack_unwrap(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.pack.unwrap", a0);
	}

	public static void client_parachute_stateInRange(Vector3 pos, float range, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.parachute.state", a0, a1);
	}

	public static void client_pet_attack(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.pet.attack", a0);
	}

	public static void client_pet_attackPet(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.pet.attackPet", a0);
	}

	public static void client_pet_dellballInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.pet.dellball", a0, a1, a2);
	}

	public static void client_pet_health(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.pet.health", a0);
	}

	public static void client_pet_nameChange(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.pet.nameChange", a0);
	}

	public static void client_pet_unFreeze(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.pet.unFreeze");
	}

	public static void client_petshop_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.petshop.buyUnlock");
	}

	public static void client_petshop_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.petshop.open", a0);
	}

	public static void client_phone_addRecent(ExtPlayer player, int? a0 = null, bool? a1 = null, string a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "client.phone.addRecent", a0, a1, a2, a3);
	}

	public static void client_phone_addWeatherForAll(int? a0 = null, int? a1 = null, int? a2 = null, int? a3 = null)
	{
		Trigger.ClientEventForAll("client.phone.addWeather", a0, a1, a2, a3);
	}

	public static void client_phone_animInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.phone.anim", a0, a1);
	}

	public static void client_phone_bell(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.bell", a0);
	}

	public static void client_phone_business_cAddOrder(ExtPlayer player, int? a0 = null, string a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.cAddOrder", a0, a1, a2);
	}

	public static void client_phone_business_cExtraCharge(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.cExtraCharge", a0, a1);
	}

	public static void client_phone_business_historyPage(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.historyPage", a0);
	}

	public static void client_phone_business_init(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.init", a0, a1, a2);
	}

	public static void client_phone_business_initStats(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.initStats", a0, a1, a2);
	}

	public static void client_phone_business_loadFailed(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.business.loadFailed");
	}

	public static void client_phone_business_successCancel(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.business.successCancel", a0);
	}

	public static void client_phone_callError(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.callError");
	}

	public static void client_phone_callStart(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.callStart");
	}

	public static void client_phone_cars_arrestedList(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.arrestedList", a0);
	}

	public static void client_phone_cars_arrestedTransferTargets(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.arrestedTransferTargets", a0);
	}

	public static void client_phone_cars_callContext(ExtPlayer player, bool? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.callContext", a0, a1);
	}

	public static void client_phone_cars_error(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.cars.error");
	}

	public static void client_phone_cars_init(ExtPlayer player, string a0 = null, bool? a1 = null, bool? a2 = null, string a3 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.init", a0, a1, a2, a3);
	}

	public static void client_phone_cars_transferDone(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.transferDone", a0);
	}

	public static void client_phone_cars_transferTargets(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.cars.transferTargets", a0);
	}

	public static void client_phone_forbes_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.forbes.init", a0);
	}

	public static void client_phone_house_init(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, string a3 = null, string a4 = null, string a5 = null, string a6 = null)
	{
		Trigger.ClientEvent(player, "client.phone.house.init", a0, a1, a2, a3, a4, a5, a6);
	}

	public static void client_phone_initMessages(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.initMessages", a0);
	}

	public static void client_phone_initNews(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.initNews", a0, a1);
	}

	public static void client_phone_mech(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.mech.");
	}

	public static void client_phone_mech_successCancel(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.mech.successCancel");
	}

	public static void client_phone_mech_successOrder(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.mech.successOrder");
	}

	public static void client_phone_mech_updateOrder(ExtPlayer player, string a0 = null, string a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mech.updateOrder", a0, a1, a2, a3, a4);
	}

	public static void client_phone_mech_updatePosOrder(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mech.updatePosOrder", a0, a1, a2);
	}

	public static void client_phone_mechjob_add(ExtPlayer player, int? a0 = null, string a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.add", a0, a1, a2, a3, a4);
	}

	public static void client_phone_mechjob_dell(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.dell", a0);
	}

	public static void client_phone_mechjob_init(ExtPlayer player, string a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.init", a0, a1, a2);
	}

	public static void client_phone_mechjob_initSelect(ExtPlayer player, string a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.initSelect", a0, a1);
	}

	public static void client_phone_mechjob_jobEnd(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.jobEnd");
	}

	public static void client_phone_mechjob_successCancel(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.mechjob.successCancel");
	}

	public static void client_phone_msgAdd(ExtPlayer player, int? a0 = null, string a1 = null, string a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.msgAdd", a0, a1, a2, a3, a4);
	}

	public static void client_phone_propertyInit(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.propertyInit", a0);
	}

	public static void client_phone_pushGallery(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.pushGallery", a0);
	}

	public static void client_phone_setMsg(ExtPlayer player, int? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.setMsg", a0, a1);
	}

	public static void client_phone_setPhoneChatStatus(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.setPhoneChatStatus", a0, a1);
	}

	public static void client_phone_setPhoneChatWrite(ExtPlayer player, int? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.setPhoneChatWrite", a0, a1);
	}

	public static void client_phone_settings_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.settings.init", a0);
	}

	public static void client_phone_successNews(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.successNews");
	}

	public static void client_phone_taxi(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.");
	}

	public static void client_phone_taxi_closeCounter(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.closeCounter");
	}

	public static void client_phone_taxi_openCounter(ExtPlayer player, string a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.openCounter", a0, a1);
	}

	public static void client_phone_taxi_successCancel(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.successCancel");
	}

	public static void client_phone_taxi_successOrder(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.successOrder");
	}

	public static void client_phone_taxi_updateCounter(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.updateCounter", a0);
	}

	public static void client_phone_taxi_updateOrder(ExtPlayer player, string a0 = null, string a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.updateOrder", a0, a1, a2, a3, a4);
	}

	public static void client_phone_taxi_updatePosOrder(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxi.updatePosOrder", a0, a1, a2);
	}

	public static void client_phone_taxijob_add(ExtPlayer player, int? a0 = null, string a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.add", a0, a1, a2, a3, a4);
	}

	public static void client_phone_taxijob_dell(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.dell", a0);
	}

	public static void client_phone_taxijob_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.init", a0);
	}

	public static void client_phone_taxijob_initSelect(ExtPlayer player, string a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.initSelect", a0, a1);
	}

	public static void client_phone_taxijob_jobEnd(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.jobEnd");
	}

	public static void client_phone_taxijob_successCancel(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.taxijob.successCancel");
	}

	public static void client_phone_tinder_addLikes(ExtPlayer player, string a0 = null, string a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.tinder.addLikes", a0, a1, a2);
	}

	public static void client_phone_tinder_addList(ExtPlayer player, string a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.phone.tinder.addList", a0, a1);
	}

	public static void client_phone_tinder_create(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.phone.tinder.create");
	}

	public static void client_phone_tinder_init(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.phone.tinder.init", a0, a1, a2);
	}

	public static void client_phone_updMsgStatus(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.phone.updMsgStatus", a0, a1, a2, a3, a4);
	}

	public static void client_phone_updateRecent(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.updateRecent", a0);
	}

	public static void client_phone_uploadPhotoResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.phone.uploadPhotoResult", a0);
	}

	public static void client_playFXonEntityBoneInRange(Vector3 pos, float range, object a0 = null, int? a1 = null, string a2 = null, string a3 = null, int? a4 = null, string a5 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.playFXonEntityBone", a0, a1, a2, a3, a4, a5);
	}

	public static void client_playFXonEntityInRange(Vector3 pos, float range, object a0 = null, string a1 = null, string a2 = null, int? a3 = null, string a4 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.playFXonEntity", a0, a1, a2, a3, a4);
	}

	public static void client_playFXonEntityOnceInRange(Vector3 pos, float range, object a0 = null, string a1 = null, string a2 = null, string a3 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.playFXonEntityOnce", a0, a1, a2, a3);
	}

	public static void client_playFXonPosInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null, string a3 = null, string a4 = null, int? a5 = null, string a6 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.playFXonPos", a0, a1, a2, a3, a4, a5, a6);
	}

	public static void client_playFXonPosOnceInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null, string a3 = null, string a4 = null, int? a5 = null, string a6 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.playFXonPosOnce", a0, a1, a2, a3, a4, a5, a6);
	}

	public static void client_playerBulletHit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client::playerBulletHit");
	}

	public static void client_playermenu_open(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null, int? a3 = null, int? a4 = null, string a5 = null, string a6 = null, string a7 = null, string a8 = null, string a9 = null, string a10 = null, string a11 = null, int? a12 = null, string a13 = null, int? a14 = null, int? a15 = null, int? a16 = null, int? a17 = null, int? a18 = null, int? a19 = null, int? a20 = null, int? a21 = null)
	{
		Trigger.ClientEvent(player, "client::playermenu:open", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20, a21);
	}

	public static void client_policecomputer_dbList(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.policecomputer.dbList", a0);
	}

	public static void client_portmenu_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.portmenu.close");
	}

	public static void client_portmenu_start(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.portmenu.start", a0);
	}

	public static void client_postavka_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.postavka.create", a0, a1, a2, a3, a4);
	}

	public static void client_postavka_createInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.postavka.create", a0, a1, a2, a3, a4);
	}

	public static void client_postavka_create_only_shape(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.postavka.create.only.shape", a0, a1, a2, a3, a4);
	}

	public static void client_postavka_removeForAll(object a0 = null)
	{
		Trigger.ClientEventForAll("client.postavka.remove", a0);
	}

	public static void client_questStore_init(ExtPlayer player, object a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.questStore.init", a0, a1);
	}

	public static void client_quest_open(ExtPlayer player, int? a0 = null, string a1 = null, int? a2 = null, int? a3 = null, int? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "client.quest.open", a0, a1, a2, a3, a4, a5);
	}

	public static void client_quest_selectedQuest(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.quest.selectedQuest", a0);
	}

	public static void client_quest_waypoint(ExtPlayer player, float? a0 = null, float? a1 = null)
	{
		Trigger.ClientEvent(player, "client.quest.waypoint", a0, a1);
	}

	public static void client_quest_waypointFail(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.quest.waypointFail");
	}

	public static void client_rating_receiveTop(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.rating.receiveTop", a0, a1);
	}

	public static void client_registration_accountExists(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.registration.accountExists", a0);
	}

	public static void client_registration_emailConfirmed(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.registration.emailConfirmed");
	}

	public static void client_registration_error(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.registration.error", a0);
	}

	public static void client_registration_sendEmail(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.registration.sendEmail");
	}

	public static void client_removeEffect_Hud(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client::removeEffect:Hud", a0);
	}

	public static void client_rentcar_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.rentcar.open", a0);
	}

	public static void client_rentcar_point(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.rentcar.point", a0);
	}

	public static void client_rewardslist_legacyOpen(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.rewardslist.legacyOpen", a0);
	}

	public static void client_rewardslist_month_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.rewardslist.month.init", a0);
	}

	public static void client_rieltagency_addBlip(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null, float? a3 = null, float? a4 = null, object a5 = null)
	{
		Trigger.ClientEvent(player, "client.rieltagency.addBlip", a0, a1, a2, a3, a4, a5);
	}

	public static void client_rieltagency_addRange(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.rieltagency.addRange", a0, a1);
	}

	public static void client_rieltagency_close(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.rieltagency.close", a0);
	}

	public static void client_rieltagency_delBlip(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.rieltagency.delBlip", a0, a1);
	}

	public static void client_rieltagency_open(ExtPlayer player, int? a0 = null, string a1 = null, int? a2 = null, string a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "client.rieltagency.open", a0, a1, a2, a3, a4);
	}

	public static void client_roulette_CHARACTER_LEAVE_PLACE(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.roulette.CHARACTER_LEAVE_PLACE");
	}

	public static void client_roulette_CHARACTER_OCCUPY_PLACE(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.CHARACTER_OCCUPY_PLACE", a0, a1, a2);
	}

	public static void client_roulette_CREATE_BET_OK(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.CREATE_BET_OK", a0, a1, a2);
	}

	public static void client_roulette_START_GAME(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.START_GAME", a0, a1);
	}

	public static void client_roulette_TOGGLE_BET(ExtPlayer player, double? a0 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.TOGGLE_BET", a0);
	}

	public static void client_roulette_betDenied(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.roulette.betDenied");
	}

	public static void client_roulette_claimResult(ExtPlayer player, int? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.claimResult", a0, a1);
	}

	public static void client_roulette_drops(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.drops", a0);
	}

	public static void client_roulette_history(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.history", a0);
	}

	public static void client_roulette_openDenied(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.roulette.openDenied");
	}

	public static void client_roulette_start(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.start", a0);
	}

	public static void client_roulette_timer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.timer", a0);
	}

	public static void client_roulette_updateWin(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.roulette.updateWin", a0, a1, a2, a3);
	}

	public static void client_sapper_close(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "client.sapper.close", a0);
	}

	public static void client_sapper_next(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.sapper.next", a0, a1, a2);
	}

	public static void client_sapper_result(ExtPlayer player, object a0 = null, int? a1 = null, int? a2 = null, string a3 = null)
	{
		Trigger.ClientEvent(player, "client.sapper.result", a0, a1, a2, a3);
	}

	public static void client_sapper_start(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.sapper.start", a0);
	}

	public static void client_savecam(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.savecam", a0);
	}

	public static void client_sawmill_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.sawmill.close");
	}

	public static void client_sawmill_start(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.sawmill.start");
	}

	public static void client_seat_yes(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "client.seat.yes", a0, a1, a2, a3);
	}

	public static void client_serverClock_sync(ExtPlayer player, long? a0 = null)
	{
		Trigger.ClientEvent(player, "client.serverClock.sync", a0);
	}

	public static void client_serverClock_syncForAll(long? a0 = null)
	{
		Trigger.ClientEventForAll("client.serverClock.sync", a0);
	}

	public static void client_server_damage_PlayerToPlayer(ExtPlayer player, ExtPlayer a0 = null, string a1 = null, int? a2 = null, int? a3 = null, int? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "client::server.damage.PlayerToPlayer", a0, a1, a2, a3, a4, a5);
	}

	public static void client_sessionWire_activate(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.sessionWire.activate", a0);
	}

	public static void client_shaxta_forceStop(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.shaxta.forceStop");
	}

	public static void client_shaxta_minigame(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.shaxta.minigame");
	}

	public static void client_shaxta_open_progress_bar(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.shaxta.open_progress_bar");
	}

	public static void client_shop_appearanceReady(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.shop.appearanceReady");
	}

	public static void client_shop_clothesSupplyRestock(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.shop.clothesSupplyRestock", a0, a1);
	}

	public static void client_shop_favorites(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.shop.favorites", a0);
	}

	public static void client_shop_open(ExtPlayer player, string a0 = null, bool? a1 = null, string a2 = null, string a3 = null, int? a4 = null, string a5 = null)
	{
		Trigger.ClientEvent(player, "client.shop.open", a0, a1, a2, a3, a4, a5);
	}

	public static void client_shop_supplyStock(ExtPlayer player, string a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "client.shop.supplyStock", a0, a1, a2);
	}

	public static void client_shop_tattoos(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.shop.tattoos", a0);
	}

	public static void client_shop_vehicleSupplyRestock(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "client.shop.vehicleSupplyRestock", a0, a1);
	}

	public static void client_shop_vehicleSupplyStock(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.shop.vehicleSupplyStock", a0, a1);
	}

	public static void client_sm_buyUnlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.sm.buyUnlock");
	}

	public static void client_sm_exit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.sm.exit");
	}

	public static void client_sm_open(ExtPlayer player, object a0 = null, object a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "client.sm.open", a0, a1, a2);
	}

	public static void client_sm_openBlack(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.sm.openBlack", a0);
	}

	public static void client_sm_openFishingShop(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.sm.openFishingShop", a0);
	}

	public static void client_sm_openSaluteShop(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.sm.openSaluteShop", a0);
	}

	public static void client_sm_openShop(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.sm.openShop", a0);
	}

	public static void client_smartphone_camera(ExtPlayer player, bool? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "__client_smartphone_camera", a0, a1);
	}

	public static void client_spawn_abort(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.spawn.abort", a0);
	}

	public static void client_spin_CLEAR_SPIN(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.spin.CLEAR_SPIN");
	}

	public static void client_spin_LEAVE_SLOT(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.spin.LEAVE_SLOT", a0);
	}

	public static void client_spin_OCCUPY_SLOT(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "client.spin.OCCUPY_SLOT", a0);
	}

	public static void client_spin_SPIN(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "client.spin.SPIN", a0, a1, a2);
	}

	public static void client_start(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.start", a0, a1);
	}

	public static void client_starterPacks_sync(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.starterPacks.sync", a0);
	}

	public static void client_streetrace_clear(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.streetrace.clear");
	}

	public static void client_streetrace_position(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.streetrace.position");
	}

	public static void client_streetrace_start(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "client.streetrace.start", a0, a1, a2, a3);
	}

	public static void client_supplyCombat_flags(ExtPlayer player, bool? a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "client.supplyCombat.flags", a0, a1);
	}

	public static void client_supplyCombat_sync(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "client.supplyCombat.sync", a0);
	}

	public static void client_supplyCombat_syncForAll(object a0 = null)
	{
		Trigger.ClientEventForAll("client.supplyCombat.sync", a0);
	}

	public static void client_table_cameras_fineResult(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.table.cameras.fineResult", a0);
	}

	public static void client_table_cameras_forceExit(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.table.cameras.forceExit");
	}

	public static void client_table_cameras_sessionEnd(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.table.cameras.sessionEnd");
	}

	public static void client_table_cameras_sessionStart(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.table.cameras.sessionStart", a0);
	}

	public static void client_tayniki_removeForAll()
	{
		Trigger.ClientEventForAll("client.tayniki.remove");
	}

	public static void client_ticket_addRender(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.ticket.addRender");
	}

	public static void client_ticket_myOpen(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.ticket.myOpen", a0);
	}

	public static void client_ticket_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.ticket.open", a0);
	}

	public static void client_ticket_removeRender(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.ticket.removeRender");
	}

	public static void client_traceCoinsExchange_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.traceCoinsExchange.close");
	}

	public static void client_traceCoinsExchange_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.traceCoinsExchange.open", a0);
	}

	public static void client_traceCoinsExchange_refresh(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.traceCoinsExchange.refresh", a0);
	}

	public static void client_updateAirdropHackStatus(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.updateAirdropHackStatus", a0, a1);
	}

	public static void client_updateAirdropHackStatusInRange(Vector3 pos, float range, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.updateAirdropHackStatus", a0, a1);
	}

	public static void client_updateMatWarHackStatus(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "client.updateMatWarHackStatus", a0, a1);
	}

	public static void client_updateMatWarHackStatusInRange(Vector3 pos, float range, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.updateMatWarHackStatus", a0, a1);
	}

	public static void client_vehicleAudio_init(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.vehicleAudio.init", a0);
	}

	public static void client_vehicleRadio_favorites(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.vehicleRadio.favorites", a0);
	}

	public static void client_vehicleRadio_open(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "client.vehicleRadio.open", a0, a1, a2, a3);
	}

	public static void client_vehicle_doorInRange(Vector3 pos, float range, object a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.vehicle.door", a0, a1, a2);
	}

	public static void client_vehicle_trunk_attachPlayerInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.vehicle.trunk.attachPlayer", a0, a1);
	}

	public static void client_vehicle_trunk_detachPlayerInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null, bool? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "client.vehicle.trunk.detachPlayer", a0, a1, a2);
	}

	public static void client_vehicleair_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.vehicleair.open", a0);
	}

	public static void client_warehouse_extractResult(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.warehouse.extractResult");
	}

	public static void client_warehouse_summary(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "client.warehouse.summary", a0);
	}

	public static void client_weapon_give(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEvent(player, "client.weapon.give", a0, a1, a2, a3, a4);
	}

	public static void client_weapon_set(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null, int? a3 = null, int? a4 = null, bool? a5 = null)
	{
		Trigger.ClientEvent(player, "client.weapon.set", a0, a1, a2, a3, a4, a5);
	}

	public static void client_wedding_open(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "client.wedding.open", a0, a1);
	}

	public static void client_xmas_loadIpls(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "client.xmas.loadIpls");
	}

	public static void closeInput(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "closeInput");
	}

	public static void closePc(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "closePc");
	}

	public static void clothes_getOffsets(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "clothes.getOffsets");
	}

	public static void confirmPlayerEnteredMineShape(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "confirmPlayerEnteredMineShape", a0);
	}

	public static void countWarZone(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null, object a3 = null, string a4 = null)
	{
		Trigger.ClientEvent(player, "countWarZone", a0, a1, a2, a3, a4);
	}

	public static void createAnimList(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "createAnimList", a0);
	}

	public static void createBlip(ExtPlayer player, string a0 = null, string a1 = null, int? a2 = null, float? a3 = null, float? a4 = null, float? a5 = null, float? a6 = null, int? a7 = null, int? a8 = null, string a9 = null, string a10 = null)
	{
		Trigger.ClientEvent(player, "createBlip", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10);
	}

	public static void createBusinessBlip(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null, string a5 = null)
	{
		Trigger.ClientEvent(player, "createBusinessBlip", a0, a1, a2, a3, a4, a5);
	}

	public static void createBusinessBlipExtra(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null, int? a5 = null, string a6 = null)
	{
		Trigger.ClientEvent(player, "createBusinessBlipExtra", a0, a1, a2, a3, a4, a5, a6);
	}

	public static void createCacheSprites(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "createCacheSprites", a0);
	}

	public static void createCheckpoint(ExtPlayer player, string a0 = null, int? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, float? a5 = null, int? a6 = null, int? a7 = null, int? a8 = null, int? a9 = null, float? a10 = null, float? a11 = null, float? a12 = null)
	{
		Trigger.ClientEvent(player, "createCheckpoint", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10, a11, a12);
	}

	public static void createGarageBlip(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "createGarageBlip", a0, a1, a2);
	}

	public static void createGarageBlipExtra(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "createGarageBlipExtra", a0, a1, a2, a3);
	}

	public static void createGarageBlipFamily(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "createGarageBlipFamily", a0, a1, a2);
	}

	public static void createMPWaypoint(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "createMPWaypoint", a0, a1, a2, a3);
	}

	public static void createPostavkaSprite(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, string a3 = null, int? a4 = null, int? a5 = null)
	{
		Trigger.ClientEvent(player, "createPostavkaSprite", a0, a1, a2, a3, a4, a5);
	}

	public static void createWarZone(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null)
	{
		Trigger.ClientEvent(player, "createWarZone", a0, a1, a2, a3, a4);
	}

	public static void createWaypoint(ExtPlayer player, float? a0 = null, float? a1 = null)
	{
		Trigger.ClientEvent(player, "createWaypoint", a0, a1);
	}

	public static void createWorkBlip(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "createWorkBlip", a0, a1, a2, a3, a4);
	}

	public static void create_blip_delivery(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "create.blip.delivery", a0, a1, a2);
	}

	public static void create_blip_postavka(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "create.blip.postavka", a0, a1, a2);
	}

	public static void deleteBlip(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "deleteBlip", a0);
	}

	public static void deleteBusinessBlip(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "deleteBusinessBlip");
	}

	public static void deleteCheckpoint(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "deleteCheckpoint", a0);
	}

	public static void deleteGarageBlip(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "deleteGarageBlip");
	}

	public static void deleteGarageBlipFamily(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "deleteGarageBlipFamily");
	}

	public static void deleteTaynikisBlipForAll()
	{
		Trigger.ClientEventForAll("deleteTaynikisBlip");
	}

	public static void deleteWaypoint(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "deleteWaypoint");
	}

	public static void deleteWorkBlip(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "deleteWorkBlip");
	}

	public static void delreport(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "delreport", a0);
	}

	public static void destroyWarZone(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "destroyWarZone", a0);
	}

	public static void detachObjectInRange(Vector3 pos, float range, object a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "detachObject", a0);
	}

	public static void dial(ExtPlayer player, object a0 = null, int? a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "dial", a0, a1, a2);
	}

	public static void doorControlForAll(object a0 = null, bool? a1 = null)
	{
		Trigger.ClientEventForAll("doorControl", a0, a1);
	}

	public static void doorsControl(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "doorsControl", a0);
	}

	public static void doorsControlForAll(string a0 = null)
	{
		Trigger.ClientEventForAll("doorsControl", a0);
	}

	public static void e_dev_animations_update_favourites(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.animations.update_favourites", a0);
	}

	public static void e_dev_animations_update_purchased(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.animations.update_purchased", a0);
	}

	public static void e_dev_arrestMenu_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.arrestMenu.close");
	}

	public static void e_dev_arrestMenu_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.arrestMenu.open", a0);
	}

	public static void e_dev_chipTuning_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.chipTuning.close");
	}

	public static void e_dev_chipTuning_open(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "e-dev.chipTuning.open", a0, a1, a2, a3, a4);
	}

	public static void e_dev_chipTuning_resync(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.chipTuning.resync", a0, a1);
	}

	public static void e_dev_creator_blips_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.creator_blips.open", a0);
	}

	public static void e_dev_creator_blips_update_poolForAll(string a0 = null)
	{
		Trigger.ClientEventForAll("e-dev.creator_blips.update-pool", a0);
	}

	public static void e_dev_crew_system_alert_markerToPlayers(ExtPlayer[] players, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null)
	{
		Trigger.ClientEventToPlayers(players, "e-dev.crew-system.alert-marker", a0, a1, a2, a3);
	}

	public static void e_dev_crew_system_update_group(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.crew-system.update-group", a0);
	}

	public static void e_dev_crew_system_update_groupToPlayers(ExtPlayer[] players, string a0 = null)
	{
		Trigger.ClientEventToPlayers(players, "e-dev.crew-system.update-group", a0);
	}

	public static void e_dev_gun_shop_buyUnlock(ExtPlayer player, string a0 = null, int? a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "e-dev.gun-shop.buyUnlock", a0, a1, a2);
	}

	public static void e_dev_gun_shop_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.gun-shop.close");
	}

	public static void e_dev_gun_shop_open(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.gun-shop.open", a0, a1);
	}

	public static void e_dev_softcheck_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.softcheck.close");
	}

	public static void e_dev_softcheck_open(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.softcheck.open", a0);
	}

	public static void e_dev_sound_manager_change_url(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.change_url", a0, a1);
	}

	public static void e_dev_sound_manager_change_volume(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.change_volume", a0, a1);
	}

	public static void e_dev_sound_manager_create3d(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.create3d", a0, a1);
	}

	public static void e_dev_sound_manager_loop3d(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.loop3d", a0, a1);
	}

	public static void e_dev_sound_manager_pause3d(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.pause3d", a0, a1);
	}

	public static void e_dev_sound_manager_stop3d(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.sound_manager.stop3d", a0);
	}

	public static void e_dev_vehicleMarket_freezeInRange(Vector3 pos, float range, object a0 = null, bool? a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "e-dev.vehicleMarket.freeze", a0, a1);
	}

	public static void e_dev_vehicleMarket_open(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "e-dev.vehicleMarket.open", a0);
	}

	public static void e_dev_wantedMenu_close(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.wantedMenu.close");
	}

	public static void e_dev_wantedMenu_open(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "e-dev.wantedMenu.open");
	}

	public static void emailfix_ingamestep(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "emailfix_ingamestep", a0);
	}

	public static void emailfixstep(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "emailfixstep", a0);
	}

	public static void enablehelicam(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "enablehelicam");
	}

	public static void escape(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "escape", a0, a1);
	}

	public static void eventsMenuShow(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "eventsMenuShow");
	}

	public static void executeCarInfo(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "executeCarInfo", a0, a1);
	}

	public static void executePersonInfo(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null, object a5 = null, object a6 = null, object a7 = null, object a8 = null)
	{
		Trigger.ClientEvent(player, "executePersonInfo", a0, a1, a2, a3, a4, a5, a6, a7, a8);
	}

	public static void executeWantedList(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "executeWantedList", a0);
	}

	public static void familyCapturePhase(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null, object a5 = null, object a6 = null, object a7 = null, object a8 = null, object a9 = null)
	{
		Trigger.ClientEvent(player, "familyCapturePhase", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9);
	}

	public static void findAnim(ExtPlayer player, float? a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "findAnim", a0, a1);
	}

	public static void follow(ExtPlayer player, bool? a0 = null)
	{
		Trigger.ClientEvent(player, "follow", a0);
	}

	public static void forceZoneRecheck(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "forceZoneRecheck");
	}

	public static void freeze(ExtPlayer player, bool? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "freeze", a0, a1);
	}

	public static void fullblockMove(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "fullblockMove", a0);
	}

	public static void gangCaptureExitGrace(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "gangCaptureExitGrace", a0);
	}

	public static void gangCaptureNotifySound(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "gangCaptureNotifySound", a0);
	}

	public static void gangCapturePhase(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null, object a5 = null, object a6 = null, object a7 = null, object a8 = null, object a9 = null)
	{
		Trigger.ClientEvent(player, "gangCapturePhase", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9);
	}

	public static void garageload(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "garageload");
	}

	public static void hitman_blip_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "hitman.blip.create", a0, a1, a2, a3);
	}

	public static void hitman_blip_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "hitman.blip.remove");
	}

	public static void hitman_blip_update(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "hitman.blip.update", a0, a1, a2);
	}

	public static void hud_cEnter(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "hud.cEnter");
	}

	public static void hud_event(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, int? a4 = null, object a5 = null)
	{
		Trigger.ClientEvent(player, "hud.event", a0, a1, a2, a3, a4, a5);
	}

	public static void hud_event_cool(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, int? a4 = null, object a5 = null)
	{
		Trigger.ClientEvent(player, "hud.event.cool", a0, a1, a2, a3, a4, a5);
	}

	public static void hud_event_proposal_cool(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, int? a4 = null, object a5 = null)
	{
		Trigger.ClientEvent(player, "hud.event.proposal.cool", a0, a1, a2, a3, a4, a5);
	}

	public static void hud_info(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "hud.info", a0, a1, a2, a3);
	}

	public static void hud_kill(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null, object a3 = null, object a4 = null, bool? a5 = null)
	{
		Trigger.ClientEvent(player, "hud.kill", a0, a1, a2, a3, a4, a5);
	}

	public static void hud_oEnter(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "hud.oEnter", a0);
	}

	public static void hud_setServerOnline(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "hud.setServerOnline", a0);
	}

	public static void inWarZone(ExtPlayer player, int? a0 = null, int? a1 = null, object a2 = null, object a3 = null, int? a4 = null, int? a5 = null, int? a6 = null, int? a7 = null, int? a8 = null, int? a9 = null, int? a10 = null)
	{
		Trigger.ClientEvent(player, "inWarZone", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a10);
	}

	public static void infoWarZone(ExtPlayer player, int? a0 = null, bool? a1 = null, object a2 = null, int? a3 = null, object a4 = null, int? a5 = null, int? a6 = null, int? a7 = null, float? a8 = null, float? a9 = null)
	{
		Trigger.ClientEvent(player, "infoWarZone", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9);
	}

	public static void initWarZone(ExtPlayer player, string a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "initWarZone", a0, a1);
	}

	public static void keyClamp_bind(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "keyClamp.bind", a0);
	}

	public static void keyClamp_unbind(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "keyClamp.unbind", a0);
	}

	public static void keyClamp_value(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "keyClamp.value", a0, a1, a2);
	}

	public static void keysMinigame_start(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "keysMinigame.start");
	}

	public static void licenses_show(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "licenses.show", a0);
	}

	public static void loadBindConfig(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "loadBindConfig", a0);
	}

	public static void loadCaptureBlips(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "loadCaptureBlips", a0);
	}

	public static void loadCasesCharacters(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "loadCasesCharacters", a0);
	}

	public static void loadChatConfig(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "loadChatConfig", a0);
	}

	public static void loadprophereForAll(float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEventForAll("loadprophere", a0, a1, a2, a3, a4);
	}

	public static void luckywheel_come(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "luckywheel.come", a0);
	}

	public static void luckywheel_cooldownUpdate(ExtPlayer player, bool? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "luckywheel.cooldownUpdate", a0, a1);
	}

	public static void luckywheel_playSpinInRange(Vector3 pos, float range, int? a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "luckywheel.playSpin", a0);
	}

	public static void luckywheel_unlock(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "luckywheel.unlock");
	}

	public static void lumberjackJob_clearInfo(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "lumberjackJob_clearInfo");
	}

	public static void lumberjackJob_setTreeInfo(ExtPlayer player, int? a0 = null, int? a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, float? a5 = null)
	{
		Trigger.ClientEvent(player, "lumberjackJob_setTreeInfo", a0, a1, a2, a3, a4, a5);
	}

	public static void lumberjackJob_startProcess(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "lumberjackJob_startProcess");
	}

	public static void lumberjackJob_stopProcess(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "lumberjackJob_stopProcess");
	}

	public static void lumberjackJob_treeFallInRange(Vector3 pos, float range, int? a0 = null, object a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, float? a5 = null)
	{
		Trigger.ClientEventInRange(pos, range, "lumberjackJob_treeFall", a0, a1, a2, a3, a4, a5);
	}

	public static void lumberjackJob_treeStateInRange(Vector3 pos, float range, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "lumberjackJob_treeState", a0, a1);
	}

	public static void lumberjackJob_updateTreeInfo(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "lumberjackJob_updateTreeInfo", a0, a1, a2);
	}

	public static void lumberjackJob_updateTreeInfoInRange(Vector3 pos, float range, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "lumberjackJob_updateTreeInfo", a0, a1, a2);
	}

	public static void mafiaLobbyFunctions_client(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "mafiaLobbyFunctions_client", a0);
	}

	public static void mafia_clearGameInfo(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "mafia_clearGameInfo");
	}

	public static void mafia_closeGameMenu(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "mafia_closeGameMenu");
	}

	public static void mafia_startGameStatusUpdate(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "mafia_startGameStatusUpdate");
	}

	public static void mafia_startSoundSpeech(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "mafia_startSoundSpeech", a0);
	}

	public static void mafia_updateMicroStatus(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "mafia_updateMicroStatus", a0);
	}

	public static void matWarDrop_hackStatus(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "matWarDrop_hackStatus", a0);
	}

	public static void matsOpen(ExtPlayer player, bool? a0 = null, bool? a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "matsOpen", a0, a1, a2);
	}

	public static void metro_server_buyTicketSuccess(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "metro.server.buyTicketSuccess", a0);
	}

	public static void mineJob_startMining(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "mineJob_startMining");
	}

	public static void mineJob_stopMining(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "mineJob_stopMining");
	}

	public static void mineJob_updateOreCarryStatus(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "mineJob_updateOreCarryStatus", a0);
	}

	public static void mineJob_updateToolInfo(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "mineJob_updateToolInfo", a0);
	}

	public static void moveSkyCamera(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "moveSkyCamera", a0, a1, a2);
	}

	public static void newPassport(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "newPassport", a0, a1);
	}

	public static void notify(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "notify", a0, a1, a2, a3);
	}

	public static void notifyBanner(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "notifyBanner", a0, a1);
	}

	public static void notifyToKey(ExtPlayer player, int? a0 = null, int? a1 = null, string a2 = null, int? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "notifyToKey", a0, a1, a2, a3, a4);
	}

	public static void objecteditor(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "objecteditor", a0);
	}

	public static void objecteditor_attach_start(ExtPlayer player, object a0 = null, int? a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "objecteditor:attach:start", a0, a1, a2);
	}

	public static void openAlco(ExtPlayer player, int? a0 = null, string a1 = null, bool? a2 = null)
	{
		Trigger.ClientEvent(player, "openAlco", a0, a1, a2);
	}

	public static void openAuto(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, string a3 = null, string a4 = null, string a5 = null, object a6 = null, bool? a7 = null, string a8 = null, string a9 = null)
	{
		Trigger.ClientEvent(player, "openAuto", a0, a1, a2, a3, a4, a5, a6, a7, a8, a9);
	}

	public static void openCityhallLiftMenu(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "openCityhallLiftMenu", a0);
	}

	public static void openDialog(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "openDialog", a0, a1);
	}

	public static void openHospitalDialog(ExtPlayer player, string a0 = null, int? a1 = null, string a2 = null, float? a3 = null, int? a4 = null)
	{
		Trigger.ClientEvent(player, "openHospitalDialog", a0, a1, a2, a3, a4);
	}

	public static void openInput(ExtPlayer player, string a0 = null, string a1 = null, int? a2 = null, string a3 = null)
	{
		Trigger.ClientEvent(player, "openInput", a0, a1, a2, a3);
	}

	public static void openMafiaHelpStartPage(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "openMafiaHelpStartPage", a0);
	}

	public static void openNewsLiftMenu(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "openNewsLiftMenu", a0);
	}

	public static void openPc(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "openPc");
	}

	public static void openSpecialChooseMenu(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "openSpecialChooseMenu", a0);
	}

	public static void openStock(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "openStock", a0);
	}

	public static void openWalkieTalkieMenu(ExtPlayer player, bool? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "openWalkieTalkieMenu", a0, a1);
	}

	public static void openlift(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "openlift", a0, a1);
	}

	public static void outWarZone(ExtPlayer player, int? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "outWarZone", a0, a1);
	}

	public static void passport_show(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "passport.show", a0);
	}

	public static void payday(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "payday", a0, a1, a2);
	}

	public static void pentload(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "pentload");
	}

	public static void phone_notify(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "phone.notify", a0, a1, a2);
	}

	public static void placeIpls_init(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "placeIpls.init", a0, a1);
	}

	public static void placeIpls_request(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "placeIpls.request", a0, a1);
	}

	public static void placeIpls_unloadAll(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "placeIpls.unloadAll", a0);
	}

	public static void playerreport_json(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "playerreport_json", a0);
	}

	public static void playerreport_ticket_json(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "playerreport_ticket_json", a0);
	}

	public static void playersWarZone(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "playersWarZone", a0, a1);
	}

	public static void popup_list_open(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "popup.list.open", a0, a1);
	}

	public static void pushChatMessage(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "pushChatMessage", a0);
	}

	public static void queue_text(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "queue.text", a0, a1);
	}

	public static void quitcmd(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "quitcmd");
	}

	public static void ready(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "ready", a0);
	}

	public static void removeAllWeapons(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "removeAllWeapons");
	}

	public static void removePostavkaSpriteInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "removePostavkaSprite", a0, a1, a2);
	}

	public static void remove_blip_cachesForAll()
	{
		Trigger.ClientEventForAll("remove.blip.caches");
	}

	public static void remove_blip_delivery(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "remove.blip.delivery");
	}

	public static void remove_blip_postavkaForAll()
	{
		Trigger.ClientEventForAll("remove.blip.postavka");
	}

	public static void reports_sync_json(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "reports_sync_json", a0);
	}

	public static void resourceSell_openMenu(ExtPlayer player, object a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "resourceSell_openMenu", a0, a1);
	}

	public static void resourceStone_clearInfo(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "resourceStone_clearInfo", a0);
	}

	public static void resourceStone_goneInRange(Vector3 pos, float range, int? a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "resourceStone_gone", a0);
	}

	public static void resourceStone_setInfo(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null)
	{
		Trigger.ClientEvent(player, "resourceStone_setInfo", a0, a1, a2, a3);
	}

	public static void resourceStone_startMine(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "resourceStone_startMine", a0, a1);
	}

	public static void resourceStone_stopMine(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "resourceStone_stopMine");
	}

	public static void resourceStone_sync(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "resourceStone_sync", a0);
	}

	public static void resourceStone_syncInRange(Vector3 pos, float range, object a0 = null)
	{
		Trigger.ClientEventInRange(pos, range, "resourceStone_sync", a0);
	}

	public static void restart(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "restart", a0, a1);
	}

	public static void restorepassstep(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "restorepassstep", a0);
	}

	public static void safeZone(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "safeZone", a0);
	}

	public static void screen(ExtPlayer player, object a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "screen", a0, a1);
	}

	public static void screenFadeOut(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "screenFadeOut", a0);
	}

	public static void sendRPMessage(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "sendRPMessage", a0, a1, a2);
	}

	public static void setClientRotationInRange(Vector3 pos, float range, int? a0 = null, float? a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "setClientRotation", a0, a1);
	}

	public static void setComponentVariation(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEvent(player, "setComponentVariation", a0, a1, a2, a3, a4);
	}

	public static void setComponentVariationForeach(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "setComponentVariationForeach");
	}

	public static void setComponentVariationInRange(Vector3 pos, float range, object a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null)
	{
		Trigger.ClientEventInRange(pos, range, "setComponentVariation", a0, a1, a2, a3, a4);
	}

	public static void setDoorLocked(ExtPlayer player, int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, bool? a4 = null, float? a5 = null)
	{
		Trigger.ClientEvent(player, "setDoorLocked", a0, a1, a2, a3, a4, a5);
	}

	public static void setDoorLockedForAll(int? a0 = null, float? a1 = null, float? a2 = null, float? a3 = null, bool? a4 = null, float? a5 = null)
	{
		Trigger.ClientEventForAll("setDoorLocked", a0, a1, a2, a3, a4, a5);
	}

	public static void setEspState(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "setEspState", a0);
	}

	public static void setFollow(ExtPlayer player, bool? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "setFollow", a0, a1);
	}

	public static void setFriend(ExtPlayer player, object a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "setFriend", a0, a1);
	}

	public static void setFriendList(ExtPlayer player, bool? a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "setFriendList", a0, a1);
	}

	public static void setIntoVehicle(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "setIntoVehicle", a0, a1);
	}

	public static void setPlayerPropIndex(ExtPlayer player, object a0 = null, int? a1 = null, int? a2 = null, int? a3 = null)
	{
		Trigger.ClientEvent(player, "setPlayerPropIndex", a0, a1, a2, a3);
	}

	public static void setPlayerPropIndexForeach(ExtPlayer player, object a0 = null, string a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "setPlayerPropIndexForeach", a0, a1, a2);
	}

	public static void setPlayerPropIndexInRange(Vector3 pos, float range, object a0 = null, int? a1 = null, int? a2 = null, int? a3 = null)
	{
		Trigger.ClientEventInRange(pos, range, "setPlayerPropIndex", a0, a1, a2, a3);
	}

	public static void setPocketEnabled(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "setPocketEnabled", a0);
	}

	public static void setResistStage(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "setResistStage");
	}

	public static void setTimeCmd(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "setTimeCmd", a0, a1, a2);
	}

	public static void setTimeCmdForAll(int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEventForAll("setTimeCmd", a0, a1, a2);
	}

	public static void setVehiclesWanted(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "setVehiclesWanted", a0);
	}

	public static void setWorldLightsForAll(bool? a0 = null)
	{
		Trigger.ClientEventForAll("setWorldLights", a0);
	}

	public static void setZoneColorForAll(int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEventForAll("setZoneColor", a0, a1);
	}

	public static void setZoneFlash(ExtPlayer player, int? a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "setZoneFlash", a0, a1, a2);
	}

	public static void setZoneFlashForAll(int? a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEventForAll("setZoneFlash", a0, a1, a2);
	}

	public static void setmyview(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "setmyview", a0);
	}

	public static void showLoader(ExtPlayer player, string a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "showLoader", a0, a1);
	}

	public static void showMafiaGameMenu(ExtPlayer player, string a0 = null, object a1 = null, object a2 = null, object a3 = null, object a4 = null, object a5 = null)
	{
		Trigger.ClientEvent(player, "showMafiaGameMenu", a0, a1, a2, a3, a4, a5);
	}

	public static void sounds_play2DRadio(ExtPlayer player, object a0 = null, float? a1 = null)
	{
		Trigger.ClientEvent(player, "sounds.play2DRadio", a0, a1);
	}

	public static void sounds_playEntityAmbientInRange(Vector3 pos, float range, string a0 = null, object a1 = null, string a2 = null)
	{
		Trigger.ClientEventInRange(pos, range, "sounds.playEntityAmbient", a0, a1, a2);
	}

	public static void sounds_playLocal(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "sounds.playLocal", a0, a1);
	}

	public static void sounds_playPosAmbientInRange(Vector3 pos, float range, string a0 = null, string a1 = null, float? a2 = null, float? a3 = null, float? a4 = null, string a5 = null)
	{
		Trigger.ClientEventInRange(pos, range, "sounds.playPosAmbient", a0, a1, a2, a3, a4, a5);
	}

	public static void sounds_stop(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "sounds.stop", a0);
	}

	public static void sounds_stop2DRadio(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "sounds.stop2DRadio");
	}

	public static void sounds_triggerInRange(Vector3 pos, float range, object a0 = null, object a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "sounds.trigger", a0, a1);
	}

	public static void spmode(ExtPlayer player, ExtPlayer a0 = null, bool? a1 = null)
	{
		Trigger.ClientEvent(player, "spmode", a0, a1);
	}

	public static void startDrivingExam(ExtPlayer player, object a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "startDrivingExam", a0, a1);
	}

	public static void startEditing(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "startEditing", a0);
	}

	public static void startObj(ExtPlayer player, int? a0 = null, int? a1 = null)
	{
		Trigger.ClientEvent(player, "startObj", a0, a1);
	}

	public static void startProp(ExtPlayer player, object a0 = null, int? a1 = null, int? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "startProp", a0, a1, a2, a3);
	}

	public static void startPropCam(ExtPlayer player, int? a0 = null, int? a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "startPropCam", a0, a1, a2);
	}

	public static void startScreenEffect(ExtPlayer player, object a0 = null, object a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "startScreenEffect", a0, a1, a2);
	}

	public static void startTestDrive(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "startTestDrive", a0);
	}

	public static void startTestV(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "startTestV", a0);
	}

	public static void startVariation(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "startVariation", a0, a1, a2, a3);
	}

	public static void startVariationCam(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "startVariationCam", a0);
	}

	public static void startVeh(ExtPlayer player, object a0 = null, object a1 = null)
	{
		Trigger.ClientEvent(player, "startVeh", a0, a1);
	}

	public static void start_JailBar_client(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "start:JailBar::client", a0, a1, a2, a3);
	}

	public static void start_PrisonBar_client(ExtPlayer player, object a0 = null, object a1 = null, int? a2 = null)
	{
		Trigger.ClientEvent(player, "start:PrisonBar::client", a0, a1, a2);
	}

	public static void stopScreenEffect(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "stopScreenEffect", a0);
	}

	public static void stop_JailBar_client(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "stop:JailBar::client");
	}

	public static void stop_PrisonBar_client(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "stop:PrisonBar::client");
	}

	public static void svem(ExtPlayer player, float? a0 = null, float? a1 = null)
	{
		Trigger.ClientEvent(player, "svem", a0, a1);
	}

	public static void syncCarryngInRange(Vector3 pos, float range, object a0 = null, string a1 = null)
	{
		Trigger.ClientEventInRange(pos, range, "syncCarryng", a0, a1);
	}

	public static void syncWP(ExtPlayer player, float? a0 = null, float? a1 = null, object a2 = null)
	{
		Trigger.ClientEvent(player, "syncWP", a0, a1, a2);
	}

	public static void test_taskPlayAnim(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "test.taskPlayAnim");
	}

	public static void toslots(ExtPlayer player, string a0 = null, string a1 = null, string a2 = null, string a3 = null)
	{
		Trigger.ClientEvent(player, "toslots", a0, a1, a2, a3);
	}

	public static void totprecoverstep(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "totprecoverstep", a0);
	}

	public static void trainSyncUpdate(ExtPlayer player, double? a0 = null, double? a1 = null, double? a2 = null)
	{
		Trigger.ClientEvent(player, "trainSyncUpdate", a0, a1, a2);
	}

	public static void tunBuySuccess(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "tunBuySuccess", a0);
	}

	public static void unMuteMeForPlayer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "unMuteMeForPlayer", a0);
	}

	public static void unMutePlayer(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "unMutePlayer", a0);
	}

	public static void unlockSlot(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "unlockSlot", a0);
	}

	public static void updateCacheSprite(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "updateCacheSprite", a0, a1, a2, a3);
	}

	public static void updateClientMafiaStandbyStatus(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "updateClientMafiaStandbyStatus", a0);
	}

	public static void updatePostavkaSpriteInRange(Vector3 pos, float range, float? a0 = null, float? a1 = null, float? a2 = null, int? a3 = null)
	{
		Trigger.ClientEventInRange(pos, range, "updatePostavkaSprite", a0, a1, a2, a3);
	}

	public static void updateVoteStatusMafiaGame(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "updateVoteStatusMafiaGame", a0);
	}

	public static void update_JailTime_client(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "update:JailTime::client", a0);
	}

	public static void update_PrisonTime_client(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "update:PrisonTime::client", a0);
	}

	public static void update_blip_delivery(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "update.blip.delivery", a0, a1, a2);
	}

	public static void v_reload(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "v_reload");
	}

	public static void vanishMode(ExtPlayer player, ExtPlayer a0 = null, bool? a1 = null, string a2 = null)
	{
		Trigger.ClientEvent(player, "vanishMode", a0, a1, a2);
	}

	public static void vehicles_mileage_onUpdate(ExtPlayer player, object a0 = null)
	{
		Trigger.ClientEvent(player, "vehicles.mileage.onUpdate", a0);
	}

	public static void voice_fullReset(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "voice.fullReset");
	}

	public static void voice_peerInvalidated(ExtPlayer player, int? a0 = null)
	{
		Trigger.ClientEvent(player, "voice.peerInvalidated", a0);
	}

	public static void voice_phoneStop(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "voice.phoneStop");
	}

	public static void wantedTrack_blip_create(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null, object a3 = null)
	{
		Trigger.ClientEvent(player, "wantedTrack.blip.create", a0, a1, a2, a3);
	}

	public static void wantedTrack_blip_remove(ExtPlayer player)
	{
		Trigger.ClientEvent(player, "wantedTrack.blip.remove");
	}

	public static void wantedTrack_blip_update(ExtPlayer player, float? a0 = null, float? a1 = null, float? a2 = null)
	{
		Trigger.ClientEvent(player, "wantedTrack.blip.update", a0, a1, a2);
	}

	public static void warZoneEnded(ExtPlayer player, string a0 = null, string a1 = null)
	{
		Trigger.ClientEvent(player, "warZoneEnded", a0, a1);
	}

	public static void world_houseIpl(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "world.houseIpl", a0);
	}

	public static void world_scene(ExtPlayer player, string a0 = null)
	{
		Trigger.ClientEvent(player, "world.scene", a0);
	}
}
