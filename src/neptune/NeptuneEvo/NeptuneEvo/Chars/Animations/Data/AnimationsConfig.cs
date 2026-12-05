using System.Collections.Generic;
using GTANetworkAPI;
using NeptuneEvo.Chars.Animations.Classes;
using Newtonsoft.Json;

namespace NeptuneEvo.Chars.Animations.Data;

public class AnimationsConfig
{
	[JsonProperty("music_url")]
	public string MusicUrl = "https://cdn.trace-rp.com/cloud/animations/music";

	[JsonProperty("default_music_volume")]
	public int DefaultMusicVolume = 8;

	[JsonProperty("animations")]
	public AnimationCategoryData[] Animations = new AnimationCategoryData[8]
	{
		new AnimationCategoryData("Действия", "action", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.handsUp",
				new AnimationData("random@mugging3", "handsup_standing_base", 49, looped: true)
			},
			{
				"animations.list.handsUp1",
				new AnimationData("anim@move_hostages@male", "male_idle", 1, looped: true)
			},
			{
				"animations.list.salute",
				new AnimationData("anim@mp_player_intincarsalutestd@ds@", "idle_a", 49, looped: true)
			},
			{
				"animations.list.salute1",
				new AnimationData("mp_player_int_uppersalute", "mp_player_int_salute", 49, looped: true)
			},
			{
				"animations.list.natMorPeh",
				new AnimationData("mp_player_intsalute", "mp_player_int_salute", 1, looped: false)
			},
			{
				"animations.list.search",
				new AnimationData("anim@gangops@morgue@table@", "player_search", 49, looped: true)
			},
			{
				"animations.list.whistle",
				new AnimationData("taxi_hail", "fp_hail_taxi", 48, looped: false)
			},
			{
				"animations.list.warmHands",
				new AnimationData("amb@world_human_stand_fire@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.waiting",
				new AnimationData("move_m@drunk@transitions", "slightly_to_idle", 1, looped: true)
			},
			{
				"animations.list.press",
				new AnimationData("amb@world_human_sit_ups@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.searchOnTheGround",
				new AnimationData("amb@world_human_bum_wash@male@high@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.flapHends",
				new AnimationData("random@car_thief@victimpoints_ig_3", "arms_waving", 1, looped: true)
			},
			{
				"animations.list.inspect",
				new AnimationData("amb@medic@standing@kneel@enter", "enter", 1, looped: true)
			},
			{
				"animations.list.inspGround",
				new AnimationData("amb@code_human_police_investigate@idle_b", "idle_f", 1, looped: true)
			},
			{
				"animations.list.pant",
				new AnimationData("timetable@reunited@ig_2", "jimmy_base", 1, looped: true)
			},
			{
				"animations.list.pushUp",
				new AnimationData("amb@world_human_push_ups@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.kick",
				new AnimationData("anim@mp_freemode_return@f@fail", "fail_a", 1, looped: true)
			},
			{
				"animations.list.expect",
				new AnimationData("amb@code_human_police_investigate@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.shrug",
				new AnimationData("gestures@m@standing@casual", "gesture_what_soft", 0, looped: false)
			},
			{
				"animations.list.showTwoFingers",
				new AnimationData("amb@code_human_in_car_mp_actions@v_sign@bodhi@rps@base", "idle_a", 49, looped: true)
			},
			{
				"animations.list.pointFinger",
				new AnimationData("gestures@m@standing@casual", "gesture_point", 48, looped: true)
			},
			{
				"animations.list.putInMouth",
				new AnimationData("mp_player_int_uppersmoke", "mp_player_int_smoke_enter", 1, looped: true)
			},
			{
				"animations.list.prayer",
				new AnimationData("pro_mcs_7_concat-0", "cs_priest_dual-0", 48, looped: true)
			},
			{
				"animations.list.drum",
				new AnimationData("amb@code_human_in_car_mp_actions@dance@bodhi@ps@base", "idle_a_fp", 1, looped: true)
			},
			{
				"animations.list.rubPalms",
				new AnimationData("amb@world_human_cop_idles@female@idle_b", "idle_d", 1, looped: true)
			},
			{
				"animations.list.rubPalms1",
				new AnimationData("move_action@p_m_one@unarmed@idle@variations", "idle_a", 1, looped: true)
			},
			{
				"animations.list.rubNeck",
				new AnimationData("amb@world_human_cop_idles@female@idle_a", "idle_c", 1, looped: true)
			},
			{
				"animations.list.rubAss",
				new AnimationData("anim@heists@team_respawn@respawn_02", "heist_spawn_02_ped_d", 0, looped: false)
			},
			{
				"animations.list.wash",
				new AnimationData("mp_safehouseshower@male@", "male_shower_idle_d", 1, looped: true)
			},
			{
				"animations.list.nervLookAround",
				new AnimationData("amb@world_human_guard_patrol@male@idle_a", "idle_b", 1, looped: true)
			},
			{
				"animations.list.pickInHands",
				new AnimationData("amb@prop_human_movie_studio_light@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.waveFinger",
				new AnimationData("gestures@m@standing@casual", "gesture_i_will", 48, looped: false)
			},
			{
				"animations.list.tackleBelly",
				new AnimationData("rcmpaparazzo1", "idle", 1, looped: true)
			},
			{
				"animations.list.tackleHeart",
				new AnimationData("rcmfanatic1out_of_breath", "p_zero_tired_01", 49, looped: true)
			},
			{
				"animations.list.tss",
				new AnimationData("anim@mp_player_intcelebrationfemale@shush", "shush", 0, looped: false)
			},
			{
				"animations.list.lyingBlow",
				new AnimationData("anim@heists@ornate_bank@hostages@hit", "player_melee_long_pistol_a", 0, looped: false)
			},
			{
				"animations.list.washFace",
				new AnimationData("missfam2_washing_face", "michael_washing_face", 1, looped: true)
			},
			{
				"animations.list.transmitOnRadio",
				new AnimationData("random@arrests", "generic_radio_chatter", 49, looped: true)
			},
			{
				"animations.list.wrtPaper",
				new AnimationData("amb@world_human_clipboard@male@idle_b", "idle_d", 49, looped: true)
			},
			{
				"animations.list.easyDance1",
				new AnimationData("amb@world_human_strip_watch_stand@male_a@base", "base", 1, looped: true)
			},
			{
				"animations.list.easyDance2",
				new AnimationData("amb@world_human_strip_watch_stand@male_a@idle_a", "idle_c", 1, looped: true)
			},
			{
				"animations.list.easyDance3",
				new AnimationData("amb@world_human_strip_watch_stand@male_b@base", "base", 1, looped: true)
			},
			{
				"animations.list.easyDance4",
				new AnimationData("amb@world_human_strip_watch_stand@male_c@base", "base", 1, looped: true)
			},
			{
				"animations.list.wrtNotebook",
				new AnimationData("amb@medic@standing@timeofdeath@base", "base", 1, looped: false)
			},
			{
				"animations.list.washFace1",
				new AnimationData("amb@world_human_bum_wash@male@high@idle_a", "idle_a", 0, looped: false)
			},
			{
				"animations.list.drinkCoffee",
				new AnimationData("amb@world_human_leaning@female@coffee@base", "base", 1, looped: false)
			},
			{
				"animations.list.copInThrong",
				new AnimationData("amb@code_human_police_crowd_control@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.layBum",
				new AnimationData("amb@lo_res_idles@", "world_human_bum_slumped_left_lo_res_base", 1, looped: true)
			},
			{
				"animations.list.lean",
				new AnimationData("amb@prop_human_bum_shopping_cart@male@idle_a", "idle_a", 1, looped: true)
			}
		}),
		new AnimationCategoryData("Позы", "pose", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.sitOnChair1",
				new AnimationData("anim@amb@business@cfm@cfm_machine_no_work@", "transition_sleep_operator", 1, looped: true)
			},
			{
				"animations.list.sitOnChair2",
				new AnimationData("switch@michael@tv_w_kids", "001520_02_mics3_14_tv_w_kids_idle_mic", 1, looped: true)
			},
			{
				"animations.list.sitOnChair3",
				new AnimationData("mp_army_contact", "positive_a", 1, looped: true)
			},
			{
				"animations.list.sitOnChair4",
				new AnimationData("random@robbery", "sit_down_idle_01", 1, looped: true)
			},
			{
				"animations.list.sitOnChair5",
				new AnimationData("anim@amb@nightclub@peds@", "anim_heists_heist_safehouse_intro_phone_couch_female", 1, looped: true)
			},
			{
				"animations.list.sitOnChair6",
				new AnimationData("anim@amb@business@cfid@cfid_desk_no_work_bgen_chair_no_work@", "transition_sleep_lazyworker", 1, looped: true)
			},
			{
				"animations.list.sitOnSofa",
				new AnimationData("timetable@maid@couch@", "base", 1, looped: true)
			},
			{
				"animations.list.expanding",
				new AnimationData("amb@code_human_in_car_mp_actions@v_sign@std@rds@base", "enter", 0, looped: false)
			},
			{
				"animations.list.handsToSide",
				new AnimationData("missfam5_yoga", "c1_pose", 1, looped: true)
			},
			{
				"animations.list.handsFeetToSide",
				new AnimationData("missfam5_yoga", "a2_pose", 1, looped: true)
			},
			{
				"animations.list.handsInSides",
				new AnimationData("amb@code_human_police_investigate@base", "base", 49, looped: true)
			},
			{
				"animations.list.handsInSides1",
				new AnimationData("amb@world_human_cop_idles@female@base", "base", 49, looped: true)
			},
			{
				"animations.list.foldHandsLookAround",
				new AnimationData("mp_corona@single_team", "single_team_intro_boss", 1, looped: true)
			},
			{
				"animations.list.foldHands",
				new AnimationData("mp_corona@single_team", "single_team_loop_boss", 1, looped: true)
			},
			{
				"animations.list.handsOverHead",
				new AnimationData("anim@heists@ornate_bank@hostages@cashier_b@", "flinch_loop_underfire", 1, looped: true)
			},
			{
				"animations.list.handsOverBack",
				new AnimationData("anim@miss@low@fin@vagos@", "idle_ped06", 49, looped: true)
			},
			{
				"animations.list.volchok",
				new AnimationData("random@peyote@fish", "wakeup_loop", 1, looped: true)
			},
			{
				"animations.list.runInPlace",
				new AnimationData("amb@world_human_jog_standing@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.runInPlaceWaggle",
				new AnimationData("amb@world_human_jog_standing@female@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.lieOnSide",
				new AnimationData("amb@world_human_bum_slumped@male@laying_on_right_side@base", "base", 1, looped: true)
			},
			{
				"animations.list.lieOnBelly",
				new AnimationData("amb@world_human_sunbathe@male@front@base", "base", 1, looped: true)
			},
			{
				"animations.list.lieOnBack1",
				new AnimationData("missfbi1", "cpr_pumpchest_idle", 1, looped: true)
			},
			{
				"animations.list.lieOnBack2",
				new AnimationData("amb@world_human_sunbathe@male@back@base", "base", 1, looped: true)
			},
			{
				"animations.list.lieOnBack3",
				new AnimationData("amb@world_human_sunbathe@male@back@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.yoga",
				new AnimationData("missfam5_yoga", "a2_to_a3", 1, looped: true)
			},
			{
				"animations.list.posSecurity",
				new AnimationData("missfbi4mcs_2", "loop_sec_b", 1, looped: true)
			},
			{
				"animations.list.showBiceps",
				new AnimationData("amb@world_human_muscle_flex@arms_in_front@base", "base", 1, looped: true)
			},
			{
				"animations.list.sit1",
				new AnimationData("anim@miss@low@fin@lamar@", "idle", 1, looped: true)
			},
			{
				"animations.list.sit3",
				new AnimationData("amb@medic@standing@tendtodead@enter", "enter", 2, looped: true)
			},
			{
				"animations.list.sit2",
				new AnimationData("amb@medic@standing@kneel@base", "base", 1, looped: true)
			},
			{
				"animations.list.cryMercy",
				new AnimationData("amb@code_human_cower@male@react_cowering", "base_front", 1, looped: true)
			},
			{
				"animations.list.warmUp",
				new AnimationData("timetable@tracy@ig_5@idle_b", "idle_d", 1, looped: true)
			},
			{
				"animations.list.foldHands2",
				new AnimationData("rcmme_amanda1", "stand_loop_cop", 49, looped: true)
			},
			{
				"animations.list.arnold",
				new AnimationData("amb@world_human_muscle_flex@arms_in_front@idle_a", "idle_b", 0, looped: false)
			},
			{
				"animations.list.standWall1",
				new AnimationData("amb@world_human_leaning@female@wall@back@holding_elbow@base", "base", 1, looped: true)
			},
			{
				"animations.list.standWall2",
				new AnimationData("amb@world_human_leaning@female@wall@back@holding_elbow@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.standWall3",
				new AnimationData("amb@world_human_leaning@male@wall@back@hands_together@base", "base", 1, looped: true)
			},
			{
				"animations.list.standWall4",
				new AnimationData("amb@world_human_leaning@male@wall@back@legs_crossed@base", "base", 1, looped: true)
			},
			{
				"animations.list.standWall5",
				new AnimationData("amb@world_human_leaning@male@wall@back@foot_up@react_shock", "front", 1, looped: true)
			},
			{
				"animations.list.standWall6",
				new AnimationData("amb@world_human_leaning@male@wall@back@hands_together@idle_b", "idle_e", 1, looped: true)
			},
			{
				"animations.list.standWall7",
				new AnimationData("amb@world_human_leaning@male@wall@back@legs_crossed@idle_a", "idle_c", 1, looped: true)
			},
			{
				"animations.list.standWall8",
				new AnimationData("amb@world_human_leaning@male@wall@back@smoking@base", "base", 1, looped: true)
			},
			{
				"animations.list.chillGaz1",
				new AnimationData("amb@world_human_picnic@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.chillGaz2",
				new AnimationData("amb@world_human_picnic@male@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.chillGaz3",
				new AnimationData("rcm_barry3", "barry_3_sit_loop", 1, looped: true)
			},
			{
				"animations.list.sunbathe",
				new AnimationData("amb@world_human_sunbathe@female@back@base", "base", 1, looped: true)
			},
			{
				"animations.list.betterHand",
				new AnimationData("amb@world_human_muscle_flex@arms_in_front@idle_a", "idle_c", 49, looped: true)
			},
			{
				"animations.list.waveHand",
				new AnimationData("amb@world_human_car_park_attendant@male@base", "base", 1, looped: true)
			},
			{
				"animations.list.meditation",
				new AnimationData("rcmcollect_paperleadinout@", "meditiate_idle", 1, looped: true)
			},
			{
				"animations.list.chesatAss",
				new AnimationData("mp_player_int_upperarse_pick", "mp_player_int_arse_pick", 49, looped: true)
			},
			{
				"animations.list.posSecurity2",
				new AnimationData("rcmepsilonism8", "base_carrier", 1, looped: true)
			}
		}),
		new AnimationCategoryData("Позитивные", "positive", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.fingUp",
				new AnimationData("anim@mp_player_intincarthumbs_upbodhi@ds@", "enter_fp", 0, looped: false)
			},
			{
				"animations.list.jumpHappy1",
				new AnimationData("amb@world_human_cheering@female_a", "base", 1, looped: true)
			},
			{
				"animations.list.jumpHappy2",
				new AnimationData("missmic_4premiere", "movie_prem_01_f_a", 1, looped: true)
			},
			{
				"animations.list.jumpHappy3",
				new AnimationData("anim@mp_player_intcelebrationfemale@freakout", "freakout", 0, looped: false)
			},
			{
				"animations.list.gordSelf1",
				new AnimationData("mini@dartsoutro", "darts_outro_03_guy2", 0, looped: false)
			},
			{
				"animations.list.gordSelf2",
				new AnimationData("mini@dartsoutro", "darts_outro_01_guy1", 0, looped: false)
			},
			{
				"animations.list.uspokoit",
				new AnimationData("amb@code_human_police_crowd_control@idle_a", "idle_c", 0, looped: false)
			},
			{
				"animations.list.applause1",
				new AnimationData("missmic_4premiere", "movie_prem_02_f_a", 49, looped: true)
			},
			{
				"animations.list.applause2",
				new AnimationData("amb@world_human_cheering@male_e", "base", 49, looped: true)
			},
			{
				"animations.list.applause3",
				new AnimationData("amb@world_human_cheering@male_a", "base", 1, looped: true)
			},
			{
				"animations.list.airkiss",
				new AnimationData("anim@mp_player_intcelebrationfemale@blow_kiss", "blow_kiss", 49, looped: true)
			},
			{
				"animations.list.kissPlayer",
				new AnimationData("mp_ped_interaction", "kisses_guy_b", 0, looped: false)
			},
			{
				"animations.list.bro",
				new AnimationData("anim@mp_player_intcelebrationmale@bro_love", "bro_love", 49, looped: true)
			},
			{
				"animations.list.fingersUp1",
				new AnimationData("anim@mp_player_intcelebrationfemale@thumbs_up", "thumbs_up", 0, looped: false)
			},
			{
				"animations.list.fingersUp2",
				new AnimationData("anim@mp_player_intupperthumbs_up", "idle_a_fp", 1, looped: true)
			},
			{
				"animations.list.jeeEst",
				new AnimationData("anim@mp_point", "1st_person_high_blocked", 1, looped: true)
			}
		}),
		new AnimationCategoryData("Негативные", "negative", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.pickInNose",
				new AnimationData("anim@mp_player_intcelebrationfemale@nose_pick", "nose_pick", 1, looped: true)
			},
			{
				"animations.list.refusal",
				new AnimationData("gestures@m@standing@casual", "gesture_nod_no_hard", 48, looped: false)
			},
			{
				"animations.list.skipHand",
				new AnimationData("taxi_hail", "forget_it", 0, looped: false)
			},
			{
				"animations.list.myatKulaki",
				new AnimationData("anim@mp_player_intcelebrationfemale@knuckle_crunch", "knuckle_crunch", 49, looped: false)
			},
			{
				"animations.list.upset",
				new AnimationData("mini@dartsoutro", "darts_outro_03_guy1", 0, looped: false)
			},
			{
				"animations.list.krytitVisok",
				new AnimationData("anim@mp_parachute_outro@female@lose", "lose_loop", 0, looped: false)
			},
			{
				"animations.list.stupid",
				new AnimationData("anim@mp_player_intcelebrationfemale@you_loco", "you_loco", 0, looped: false)
			},
			{
				"animations.list.handFace",
				new AnimationData("anim@mp_player_intcelebrationfemale@face_palm", "face_palm", 49, looped: false)
			},
			{
				"animations.list.shootingGun1",
				new AnimationData("amb@world_human_superhero@male@space_pistol@idle_a", "idle_b", 0, looped: false)
			},
			{
				"animations.list.shootingGun2",
				new AnimationData("anim@deathmatch_intros@2hcombat_mgmale", "intro_male_mg_c", 0, looped: false)
			},
			{
				"animations.list.baseball",
				new AnimationData("anim@deathmatch_intros@melee@2h", "intro_male_melee_2h_b_gclub", 0, looped: false)
			},
			{
				"animations.list.stand",
				new AnimationData("anim@deathmatch_intros@unarmed", "intro_male_unarmed_b", 0, looped: false)
			},
			{
				"animations.list.rage",
				new AnimationData("oddjobs@towingangryidle_a", "idle_c", 1, looped: true)
			},
			{
				"animations.list.showFuck",
				new AnimationData("anim@mp_player_intupperfinger", "idle_a_fp", 49, looped: true)
			},
			{
				"animations.list.facepalm",
				new AnimationData("anim@mp_player_intcelebrationmale@face_palm", "face_palm", 49, looped: true)
			},
			{
				"animations.list.badger",
				new AnimationData("anim@mp_player_intcelebrationmale@cry_baby", "cry_baby", 0, looped: false)
			},
			{
				"animations.list.badger1",
				new AnimationData("anim@mp_player_intcelebrationfemale@jazz_hands", "jazz_hands", 0, looped: false)
			},
			{
				"animations.list.badger2",
				new AnimationData("anim@mp_player_intcelebrationfemale@thumb_on_ears", "thumb_on_ears", 0, looped: false)
			},
			{
				"animations.list.badger3",
				new AnimationData("anim@mp_player_intcelebrationmale@thumb_on_ears", "thumb_on_ears", 0, looped: false)
			},
			{
				"animations.list.ugrozhat",
				new AnimationData("anim@mp_player_intcelebrationmale@cut_throat", "cut_throat", 1, looped: true)
			},
			{
				"animations.list.krytitVisok2",
				new AnimationData("anim@mp_player_intcelebrationmale@you_loco", "you_loco", 1, looped: true)
			},
			{
				"animations.list.crazy",
				new AnimationData("anim@mp_player_intcelebrationmale@freakout", "freakout", 1, looped: true)
			},
			{
				"animations.list.stinks",
				new AnimationData("anim@mp_player_intcelebrationmale@stinker", "stinker", 1, looped: true)
			},
			{
				"animations.list.whatTheHeck",
				new AnimationData("amb@code_human_police_investigate@idle_a", "idle_c", 0, looped: false)
			}
		}),
		new AnimationCategoryData("Танцы", "dances", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.dj",
				new AnimationData("anim@mp_player_intcelebrationfemale@dj", "dj", 1, looped: true)
			},
			{
				"animations.list.easyDance15",
				new AnimationData("misscarsteal4@toilet", "desperate_toilet_idle_a", 1, looped: true)
			},
			{
				"animations.list.lesgin",
				new AnimationData("special_ped@mountain_dancer@monologue_2@monologue_2a", "mnt_dnc_angel", 1, looped: true)
			},
			{
				"animations.list.hardBass",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_b@", "high_center", 1, looped: true)
			},
			{
				"animations.list.twerk",
				new AnimationData("switch@trevor@mocks_lapdance", "001443_01_trvs_28_idle_stripper", 1, looped: true)
			},
			{
				"animations.list.clap",
				new AnimationData("anim@amb@nightclub@djs@black_madonna@", "dance_a_loop_blamadon", 1, looped: true)
			},
			{
				"animations.list.dance1",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_a@", "high_center", 1, looped: true)
			},
			{
				"animations.list.dance2",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_a@", "high_center_up", 1, looped: true)
			},
			{
				"animations.list.dance3",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_a@", "med_center_up", 1, looped: true)
			},
			{
				"animations.list.dance4",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_a@", "med_left", 1, looped: true)
			},
			{
				"animations.list.dance5",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_09_v1_female^1", 1, looped: true)
			},
			{
				"animations.list.dance6",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_09_v2_female^1", 1, looped: true)
			},
			{
				"animations.list.dance7",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_09_v2_female^3", 1, looped: true)
			},
			{
				"animations.list.dance8",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_09_v2_male^2", 1, looped: true)
			},
			{
				"animations.list.dance9",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_09_v2_male^4", 1, looped: true)
			},
			{
				"animations.list.dance10",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_11_v1_female^3", 1, looped: true)
			},
			{
				"animations.list.dance11",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_11_v2_female^3", 1, looped: true)
			},
			{
				"animations.list.dance12",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_11_v2_male^5", 1, looped: true)
			},
			{
				"animations.list.dance13",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_15_v1_male^1", 1, looped: true)
			},
			{
				"animations.list.dance14",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_15_v2_female^3", 1, looped: true)
			},
			{
				"animations.list.dance15",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_facedj@", "hi_dance_facedj_17_v2_female^3", 1, looped: true)
			},
			{
				"animations.list.dance16",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_09_v1_female^1", 1, looped: true)
			},
			{
				"animations.list.dance17",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_09_v1_female^3", 1, looped: true)
			},
			{
				"animations.list.dance18",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_09_v2_female^1", 1, looped: true)
			},
			{
				"animations.list.dance19",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_09_v2_female^3", 1, looped: true)
			},
			{
				"animations.list.dance20",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_11_v1_male^3", 1, looped: true)
			},
			{
				"animations.list.dance21",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_15_v2_male^4", 1, looped: true)
			},
			{
				"animations.list.dance22",
				new AnimationData("anim@amb@nightclub@dancers@crowddance_groups@", "hi_dance_crowd_17_v2_female^2", 1, looped: true)
			},
			{
				"animations.list.dance23",
				new AnimationData("anim@amb@nightclub@lazlow@hi_dancefloor@", "crowddance_hi_11_handup_laz", 1, looped: true)
			},
			{
				"animations.list.dance24",
				new AnimationData("anim@amb@nightclub@lazlow@hi_podium@", "danceidle_hi_15_crazyrobot_laz", 1, looped: true)
			},
			{
				"animations.list.dance25",
				new AnimationData("anim@amb@nightclub@lazlow@hi_podium@", "danceidle_hi_17_smackthat_laz", 1, looped: true)
			},
			{
				"animations.list.dance26",
				new AnimationData("anim@amb@nightclub@lazlow@hi_podium@", "danceidle_hi_17_spiderman_laz", 1, looped: true)
			},
			{
				"animations.list.dance27",
				new AnimationData("anim@amb@nightclub@lazlow@hi_podium@", "danceidle_mi_17_crotchgrab_laz", 1, looped: true)
			},
			{
				"animations.list.dance28",
				new AnimationData("anim@amb@nightclub@lazlow@hi_railing@", "ambclub_09_mi_hi_bellydancer_laz", 1, looped: true)
			},
			{
				"animations.list.dance29",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@female@var_a@", "high_center", 1, looped: true)
			},
			{
				"animations.list.dance30",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@female@var_a@", "high_center_down", 1, looped: true)
			},
			{
				"animations.list.dance31",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@female@var_a@", "low_center_up", 1, looped: true)
			},
			{
				"animations.list.dance32",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@female@var_b@", "high_center_up", 1, looped: true)
			},
			{
				"animations.list.dance33",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@male@var_b@", "high_center_down", 1, looped: true)
			},
			{
				"animations.list.dance34",
				new AnimationData("misschinese2_crystalmazemcs1_cs", "dance_loop_tao", 1, looped: true)
			},
			{
				"animations.list.dance35",
				new AnimationData("misschinese2_crystalmazemcs1_ig", "dance_loop_tao", 1, looped: true)
			},
			{
				"animations.list.dance36",
				new AnimationData("move_clown@p_m_two_idles@", "fidget_short_dance", 1, looped: true)
			},
			{
				"animations.list.dance37",
				new AnimationData("rcmnigel1bnmt_1b", "dance_loop_tyler", 1, looped: true)
			},
			{
				"animations.list.dance38",
				new AnimationData("missfbi3_sniping", "dance_m_default", 1, looped: true)
			},
			{
				"animations.list.dance39",
				new AnimationData("anim@amb@nightclub@mini@dance@dance_solo@female@var_b@", "med_center", 1, looped: true)
			},
			{
				"animations.list.dance40",
				new AnimationData("anim@amb@casino@mini@dance@dance_solo@female@var_b@", "med_center", 1, looped: true)
			},
			{
				"animations.list.stripDance1",
				new AnimationData("anim@amb@nightclub@peds@", "mini_strip_club_lap_dance_ld_girl_a_song_a_p1", 1, looped: true)
			},
			{
				"animations.list.stripDance2",
				new AnimationData("mini@strip_club@lap_dance@ld_girl_a_song_a_p2", "ld_girl_a_song_a_p2_f", 1, looped: true)
			},
			{
				"animations.list.stripDance3",
				new AnimationData("mp_am_stripper", "lap_dance_girl", 1, looped: true)
			},
			{
				"animations.list.stripDance4",
				new AnimationData("mini@strip_club@private_dance@part2", "priv_dance_p2", 1, looped: true)
			},
			{
				"animations.list.stripDance5",
				new AnimationData("mini@strip_club@private_dance@part3", "priv_dance_p3", 1, looped: true)
			},
			{
				"animations.list.stripDance6",
				new AnimationData("oddjobs@assassinate@multi@yachttarget@lapdance", "yacht_ld_f", 1, looped: true)
			},
			{
				"animations.list.stripDance7",
				new AnimationData("mp_safehouse", "lap_dance_girl", 1, looped: true)
			},
			{
				"animations.list.stripDance8",
				new AnimationData("mini@strip_club@lap_dance_2g@ld_2g_p2", "ld_2g_p2_s1", 1, looped: true)
			},
			{
				"animations.list.stripDance9",
				new AnimationData("amb@world_human_prostitute@cokehead@idle_a", "idle_a", 1, looped: true)
			},
			{
				"animations.list.stripDance10",
				new AnimationData("amb@world_human_prostitute@cokehead@idle_a", "idle_b", 1, looped: true)
			},
			{
				"animations.list.stripDance11",
				new AnimationData("amb@world_human_prostitute@cokehead@idle_a", "idle_c", 1, looped: true)
			},
			{
				"animations.list.stripDance12",
				new AnimationData("mini@strip_club@lap_dance_2g@ld_2g_p1", "ld_2g_p1_s1", 1, looped: true)
			},
			{
				"animations.list.stripDance13",
				new AnimationData("mini@strip_club@lap_dance_2g@ld_2g_p1", "ld_2g_p1_s2", 1, looped: true)
			}
		}),
		new AnimationCategoryData("Другое", "etc", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.guitarist",
				new AnimationData("anim@mp_player_intcelebrationfemale@air_guitar", "air_guitar", 0, looped: false)
			},
			{
				"animations.list.kachatMyshtsy",
				new AnimationData("anim@mp_player_intcelebrationmale@peace", "peace", 0, looped: false)
			},
			{
				"animations.list.chicken",
				new AnimationData("anim@mp_player_intcelebrationfemale@chicken_taunt", "chicken_taunt", 0, looped: false)
			},
			{
				"animations.list.lomka",
				new AnimationData("creatures@rottweiler@melee@", "victim_takedown_from_front", 0, looped: false)
			},
			{
				"animations.list.rock",
				new AnimationData("amb@code_human_in_car_mp_actions@rock@bodhi@rps@base", "idle_a", 48, looped: true)
			},
			{
				"animations.list.rock2",
				new AnimationData("amb@code_human_in_car_mp_actions@rock@bodhi@rps@base", "idle_a", 48, looped: true)
			},
			{
				"animations.list.waveHands",
				new AnimationData("random@gang_intimidation@", "001445_01_gangintimidation_1_female_wave_loop", 49, looped: true)
			},
			{
				"animations.list.karate",
				new AnimationData("anim@mp_player_intcelebrationmale@karate_chops", "karate_chops", 1, looped: true)
			},
			{
				"animations.list.sexMale1",
				new AnimationData("misscarsteal2pimpsex", "pimpsex_punter", 1, looped: true)
			},
			{
				"animations.list.sexMale2",
				new AnimationData("misscarsteal2pimpsex", "shagloop_pimp", 1, looped: true)
			},
			{
				"animations.list.sexMale3",
				new AnimationData("rcmpaparazzo_2", "shag_loop_a", 1, looped: true)
			},
			{
				"animations.list.sexFemale1",
				new AnimationData("misscarsteal2pimpsex", "pimpsex_hooker", 1, looped: true)
			},
			{
				"animations.list.sexFemale2",
				new AnimationData("misscarsteal2pimpsex", "shagloop_hooker", 1, looped: true)
			},
			{
				"animations.list.sexFemale3",
				new AnimationData("rcmpaparazzo_2", "shag_loop_poppy", 1, looped: true)
			},
			{
				"animations.list.pullHands",
				new AnimationData("mp_player_int_upperwank", "mp_player_int_wank_01", 49, looped: true)
			},
			{
				"animations.list.trup",
				new AnimationData("anim@melee@machete@streamed_core@", "victim_front_takedown", 1, looped: false)
			},
			{
				"animations.list.photographer",
				new AnimationData("anim@mp_player_intcelebrationfemale@photography", "photography", 0, looped: false)
			}
		}),
		new AnimationCategoryData("Эксклюзивные", "exclusive", new Dictionary<string, AnimationData>
		{
			{
				"animations.list.BlindingLights",
				new AnimationData("majestic_animations", "blinding_lights", 0, looped: false, allowSprint: false, 0, "blinding_lights")
			},
			{
				"animations.list.BoogieDown",
				new AnimationData("majestic_animations", "boogie_down", 1, looped: true, allowSprint: false, 500, "boogie_down")
			},
			{
				"animations.list.KneeSlapper",
				new AnimationData("majestic_animations", "cowboy_dance", 1, looped: true, allowSprint: false, 500, "knee_slapper")
			},
			{
				"animations.list.Crossbounce",
				new AnimationData("majestic_animations", "crossbounce", 1, looped: true, allowSprint: false, 500, "crossbounce")
			},
			{
				"animations.list.DiscoFever",
				new AnimationData("majestic_animations", "disco_dance", 1, looped: true, allowSprint: false, 500, "disco_fever")
			},
			{
				"animations.list.DontStartNow",
				new AnimationData("majestic_animations", "dont_start_now", 1, looped: true, allowSprint: false, 500, "dont_start_now")
			},
			{
				"animations.list.Floss",
				new AnimationData("majestic_animations", "floss_dance", 1, looped: true, allowSprint: false, 500, "floss")
			},
			{
				"animations.list.Fresh",
				new AnimationData("majestic_animations", "fresh", 1, looped: true, allowSprint: false, 500, "fresh")
			},
			{
				"animations.list.GangnamStyle",
				new AnimationData("majestic_animations", "gangnam_style", 1, looped: true, allowSprint: false, 500, "gangnam_style")
			},
			{
				"animations.list.HeartRizon",
				new AnimationData("majestic_animations", "i_heart_you", 0, looped: false, allowSprint: false, 500)
			},
			{
				"animations.list.JabbaSwitchway",
				new AnimationData("majestic_animations", "jabba_switchway", 1, looped: true, allowSprint: false, 500, "jabba_switchway")
			},
			{
				"animations.list.TheMacarena",
				new AnimationData("majestic_animations", "macarena", 1, looped: true, allowSprint: false, 500, "macarena")
			},
			{
				"animations.list.LastForever",
				new AnimationData("majestic_animations", "last_forever", 1, looped: true, allowSprint: false, 500, "last_forever", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "last_forever_2", 1, looped: true)
				})
			},
			{
				"animations.list.RideThePony",
				new AnimationData("majestic_animations", "ridethepony_v2", 1, looped: true, allowSprint: false, 500, "ride_the_pony")
			},
			{
				"animations.list.Rollie",
				new AnimationData("majestic_animations", "rollie", 1, looped: true, allowSprint: false, 500, "rollie")
			},
			{
				"animations.list.SaySo",
				new AnimationData("majestic_animations", "say_so", 1, looped: true, allowSprint: false, 500, "say_so")
			},
			{
				"animations.list.SignatureShuffle",
				new AnimationData("majestic_animations", "shuffle2", 1, looped: true, allowSprint: false, 500, "signature_shuffle")
			},
			{
				"animations.list.SquatKick",
				new AnimationData("majestic_animations", "squat_kick", 1, looped: true, allowSprint: false, 500, "squat_kick")
			},
			{
				"animations.list.StepItUp",
				new AnimationData("majestic_animations", "step_it_up", 0, looped: false, allowSprint: false, 500, "step_it_up")
			},
			{
				"animations.list.TheFlow",
				new AnimationData("majestic_animations", "the_flow", 1, looped: true, allowSprint: false, 500, "the_flow")
			},
			{
				"animations.list.TheRenegade",
				new AnimationData("majestic_animations_2", "renegade", 1, looped: true, allowSprint: false, 500, "the_renegade")
			},
			{
				"animations.list.Stuck",
				new AnimationData("majestic_animations_2", "stuck", 1, looped: true, allowSprint: false, 500, "stuck")
			},
			{
				"animations.list.PumpUpTheJam",
				new AnimationData("majestic_animations_2", "pump_up", 1, looped: true, allowSprint: false, 500, "pump_up")
			},
			{
				"animations.list.Socks",
				new AnimationData("majestic_animations_2", "socks", 1, looped: true, allowSprint: false, 0, "socks")
			},
			{
				"animations.list.MyWorld",
				new AnimationData("majestic_animations_2", "my_world", 1, looped: true, allowSprint: false, 500, "my_world", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "my_world_2", 1, looped: true)
				})
			},
			{
				"animations.list.WakeUp",
				new AnimationData("majestic_animations_2", "wake_up", 1, looped: true, allowSprint: false, 500, "wake_up")
			},
			{
				"animations.list.OndaOnda",
				new AnimationData("majestic_animations_2", "onda", 1, looped: true, allowSprint: false, 500, "onda")
			},
			{
				"animations.list.GetGriddy",
				new AnimationData("majestic_animations_2", "gridy", 1, looped: true, allowSprint: false, 500, "get_griddy")
			},
			{
				"animations.list.HitIt",
				new AnimationData("majestic_animations_2", "hit_it", 1, looped: true, allowSprint: false, 500, "hit_it")
			},
			{
				"animations.list.LeaveTheDoorOpen",
				new AnimationData("majestic_animations_2", "leave_door_open", 1, looped: true, allowSprint: false, 0, "leave_door_open")
			},
			{
				"animations.list.ChickenWingIt",
				new AnimationData("majestic_animations_2", "chicken_wing", 1, looped: true, allowSprint: false, 0, "chicken_wing")
			},
			{
				"animations.list.Savage",
				new AnimationData("majestic_animations_2", "savage", 1, looped: true, allowSprint: false, 500, "savage")
			},
			{
				"animations.list.ElectroSwing",
				new AnimationData("majestic_animations_2", "electro_swing", 1, looped: true, allowSprint: false, 500, "electro_swing")
			},
			{
				"animations.list.Sprinkler",
				new AnimationData("majestic_animations_2", "sprinkler", 1, looped: true, allowSprint: false, 500, "sprinkler")
			},
			{
				"animations.list.Smeeze",
				new AnimationData("majestic_animations_3", "smeeze", 1, looped: true, allowSprint: false, 500, "smeeze")
			},
			{
				"animations.list.GoMufasa",
				new AnimationData("majestic_animations_3", "mufasa", 1, looped: true, allowSprint: false, 500, "mufasa")
			},
			{
				"animations.list.HeyNow",
				new AnimationData("majestic_animations_3", "hey_now", 1, looped: true, allowSprint: false, 0, "hey_now", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "hey_now_2", 1, looped: true)
				})
			},
			{
				"animations.list.BuildUp",
				new AnimationData("majestic_animations_3", "build_up", 1, looped: true, allowSprint: false, 0, "build_up")
			},
			{
				"animations.list.TakeTheL",
				new AnimationData("majestic_animations_3", "take_the_l", 1, looped: true, allowSprint: false, 500, "take_the_l")
			},
			{
				"animations.list.Breakdown",
				new AnimationData("majestic_animations", "hip_hop", 1, looped: true, allowSprint: false, 500, "breakdown")
			},
			{
				"animations.list.IAintAfraid",
				new AnimationData("majestic_animations_3", "i_aint_afraid", 1, looped: true, allowSprint: false, 500, "i_aint_afraid")
			},
			{
				"animations.list.GetGone",
				new AnimationData("majestic_animations_3", "get_gone", 1, looped: true, allowSprint: false, 500, "get_gone")
			},
			{
				"animations.list.MaximumBounce",
				new AnimationData("majestic_animations_3", "maximum_bounce", 1, looped: true, allowSprint: false, 500, "maximum_bounce")
			},
			{
				"animations.list.ILikeToMoveIt",
				new AnimationData("majestic_animations_3", "like_to_move", 33, looped: true, allowSprint: false, 500, "like_to_move")
			},
			{
				"animations.list.LeiltElomr",
				new AnimationData("majestic_animations_3", "leilt_elomr", 1, looped: true, allowSprint: false, 500, "leilt_elomr")
			},
			{
				"animations.list.Tidy",
				new AnimationData("majestic_animations_3", "tidy", 1, looped: true, allowSprint: false, 500, "tidy")
			},
			{
				"animations.list.BhangraBoogie",
				new AnimationData("majestic_animations_3", "bhangra_boogie", 1, looped: true, allowSprint: false, 500, "bhangra_boogie")
			},
			{
				"animations.list.OutWest",
				new AnimationData("majestic_animations_3", "out_west", 1, looped: true, allowSprint: false, 0, "out_west")
			},
			{
				"animations.list.ToosieSlide",
				new AnimationData("majestic_animations_3", "toosie_slide", 1, looped: true, allowSprint: false, 0, "toosie_slide")
			},
			{
				"animations.list.PullUp",
				new AnimationData("majestic_animations_3", "pull_up", 1, looped: true, allowSprint: false, 0, "pull_up")
			},
			{
				"animations.list.TheCraneKick",
				new AnimationData("majestic_animations_3", "the_crane_kick", 0, looped: false, allowSprint: false, 500, "the_crane_kick")
			},
			{
				"animations.list.BillyBounce",
				new AnimationData("majestic_animations_3", "billy_bounce", 1, looped: true, allowSprint: false, 0, "billy_bounce")
			},
			{
				"animations.list.ElectroShuffle",
				new AnimationData("majestic_animations_3", "electro_shuffle", 1, looped: true, allowSprint: false, 0, "electro_shuffle")
			},
			{
				"animations.list.WorkItOut",
				new AnimationData("majestic_animations_4", "work_it_out", 1, looped: true, allowSprint: false, 0, "work_it_out")
			},
			{
				"animations.list.Zany",
				new AnimationData("majestic_animations_2", "zany", 1, looped: true, allowSprint: false, 0, "zany")
			},
			{
				"animations.list.SmoothMoves",
				new AnimationData("majestic_animations_3", "smooth_moves", 1, looped: true, allowSprint: false, 0, "smooth_moves")
			},
			{
				"animations.list.Vivacious",
				new AnimationData("majestic_animations_4", "vivacious", 1, looped: true, allowSprint: false, 0, "vivacious")
			},
			{
				"animations.list.Hula",
				new AnimationData("majestic_animations_4", "hula", 1, looped: true, allowSprint: false, 500, "hula")
			},
			{
				"animations.list.TrueHeart",
				new AnimationData("majestic_animations_4", "true_heart", 1, looped: true, allowSprint: false, 500, "true_heart")
			},
			{
				"animations.list.Reanimated",
				new AnimationData("majestic_animations_4", "reanimated", 1, looped: true, allowSprint: false, 0, "reanimated")
			},
			{
				"animations.list.InDaParty",
				new AnimationData("majestic_animations_4", "in_da_party", 33, looped: true, allowSprint: false, 0, "in_da_party")
			},
			{
				"animations.list.BimBamBoom",
				new AnimationData("majestic_animations_4", "bim_bam_boom", 1, looped: true, allowSprint: false, 0, "bim_bam_boom")
			},
			{
				"animations.list.WannaSeeMe",
				new AnimationData("majestic_animations_4", "wanna_see_me", 1, looped: true, allowSprint: false, 500, "wanna_see_me")
			},
			{
				"animations.list.DynamicShuffle",
				new AnimationData("majestic_animations_4", "dynamic_shuffle", 1, looped: true, allowSprint: false, 500, "dynamic_shuffle")
			},
			{
				"animations.list.NeverGonna",
				new AnimationData("majestic_animations_4", "never_gonna", 1, looped: true, allowSprint: false, 0, "never_gonna")
			},
			{
				"animations.list.FrightFunk",
				new AnimationData("majestic_animations_4", "fright_funk", 1, looped: true, allowSprint: false, 0, "fright_funk")
			},
			{
				"animations.list.Jitterbug",
				new AnimationData("majestic_animations_4", "jitterbug", 1, looped: true, allowSprint: false, 500, "jitterbug")
			},
			{
				"animations.list.Infectious",
				new AnimationData("majestic_animations_4", "infectious", 1, looped: true, allowSprint: false, 500, "infectious")
			},
			{
				"animations.list.WhereIsMatt",
				new AnimationData("majestic_animations_4", "where_is_matt", 1, looped: true, allowSprint: false, 500, "where_is_matt")
			},
			{
				"animations.list.SavorTheW",
				new AnimationData("majestic_animations_4", "savor_the_w", 1, looped: true, allowSprint: false, 0, "savor_the_w")
			},
			{
				"animations.list.DanceTherapy",
				new AnimationData("majestic_animations_5", "dance_therapy", 1, looped: true, allowSprint: false, 500, "dance_therapy")
			},
			{
				"animations.list.Intensity",
				new AnimationData("majestic_animations_5", "intensity", 1, looped: true, allowSprint: false, 500, "intensity")
			},
			{
				"animations.list.RushinAround",
				new AnimationData("majestic_animations_5", "rushin_around", 1, looped: true, allowSprint: false, 0, "rushin_around")
			},
			{
				"animations.list.AdvancedMath",
				new AnimationData("majestic_animations_5", "advanced_math", 1, looped: true, allowSprint: false, 500, "advanced_math")
			},
			{
				"animations.list.BoldStance",
				new AnimationData("majestic_animations_5", "bold_stance", 1, looped: true, allowSprint: false, 500, "bold_stance")
			},
			{
				"animations.list.Freemix",
				new AnimationData("majestic_animations_5", "freemix", 1, looped: true, allowSprint: false, 0, "freemix")
			},
			{
				"animations.list.Extraterrestrial",
				new AnimationData("majestic_animations_5", "extraterrestrial", 1, looped: true, allowSprint: false, 500, "extraterrestrial")
			},
			{
				"animations.list.Crabby",
				new AnimationData("majestic_animations_5", "crabby", 1, looped: true, allowSprint: false, 0, "crabby")
			},
			{
				"animations.list.Lavish",
				new AnimationData("majestic_animations_5", "lavish", 1, looped: true, allowSprint: false, 500, "lavish")
			},
			{
				"animations.list.MimeTime",
				new AnimationData("majestic_animations_5", "mime_time", 1, looped: true, allowSprint: false, 500, "mime_time")
			},
			{
				"animations.list.TaiChi",
				new AnimationData("majestic_animations_5", "tai_chi", 1, looped: true, allowSprint: false, 500, "tai_chi")
			},
			{
				"animations.list.LilBounce",
				new AnimationData("majestic_animations_props", "hydraulics_player", 33, looped: true, allowSprint: false, 0, "lil_bounce", new List<AnimationPropsData>
				{
					new AnimationPropsData("hydraulics_vehicle", "majestic_animations_props", "hydraulics_vehicle", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Daydream",
				new AnimationData("majestic_animations_5", "daydream", 1, looped: true, allowSprint: false, 500, "daydream")
			},
			{
				"animations.list.WorkIt",
				new AnimationData("majestic_animations_5", "work_it", 1, looped: true, allowSprint: false, 500, "work_it")
			},
			{
				"animations.list.Slick",
				new AnimationData("majestic_animations_5", "slick", 1, looped: true, allowSprint: false, 500, "slick")
			},
			{
				"animations.list.Bombastic",
				new AnimationData("majestic_animations_5", "bombastic", 1, looped: true, allowSprint: false, 500, "bombastic")
			},
			{
				"animations.list.ItsaVibe",
				new AnimationData("majestic_animations_5", "its_a_vibe", 1, looped: true, allowSprint: false, 500, "its_a_vibe")
			},
			{
				"animations.list.WuTangIsForever",
				new AnimationData("majestic_animations_5", "wutang_is_forever", 1, looped: true, allowSprint: false, 0, "wutang_is_forever")
			},
			{
				"animations.list.RootinTootin",
				new AnimationData("majestic_animations_5", "rootin_tootin", 0, looped: false, allowSprint: false, 500, "rootin_tootin")
			},
			{
				"animations.list.Triumphant",
				new AnimationData("majestic_animations_5", "triumphant", 1, looped: true, allowSprint: false, 500, "triumphant")
			},
			{
				"animations.list.LilDiplodoculus",
				new AnimationData("majestic_animations_props", "alfredo_player", 33, looped: true, allowSprint: false, 0, "lil_diplodoculus", new List<AnimationPropsData>
				{
					new AnimationPropsData("alfredo_gadget", "majestic_animations_props", "alfredo_gadget", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Frolic",
				new AnimationData("majestic_animations_props", "layers_player", 1, looped: true, allowSprint: false, 0, "frolic", new List<AnimationPropsData>
				{
					new AnimationPropsData("layers_gadget", "majestic_animations_props", "layers_gadget_left", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("layers_gadget", "majestic_animations_props", "layers_gadget_right", 57005, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PhoneItIn",
				new AnimationData("majestic_animations_props", "epic_sax", 1, looped: true, allowSprint: false, 0, "phone_it_in", new List<AnimationPropsData>
				{
					new AnimationPropsData("epic_sax", "", "", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LlamaBell",
				new AnimationData("majestic_animations_props", "llama_cowbell", 1, looped: true, allowSprint: false, 500, "llama_bell", new List<AnimationPropsData>
				{
					new AnimationPropsData("llama_cowbell", "", "", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("llama_stick", "", "", 57005, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MajesticCoinFlip",
				new AnimationData("majestic_animations_props", "majestic_flipped", 0, looped: false, allowSprint: false, 500, "majestic_coinflip", new List<AnimationPropsData>
				{
					new AnimationPropsData("majestic_coin", "majestic_animations_props", "majestic_coin", 57005, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilFloaticorn",
				new AnimationData("majestic_animations_props", "llama_float_player", 33, looped: true, allowSprint: false, 0, "lil_floaticorn", new List<AnimationPropsData>
				{
					new AnimationPropsData("llama_float", "majestic_animations_props", "llama_float", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Glowsticks",
				new AnimationData("majestic_animations_props", "glowstick_dance", 1, looped: true, allowSprint: false, 500, "glowsticks", new List<AnimationPropsData>
				{
					new AnimationPropsData("glowstick_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("glowstick_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ShakeItUp",
				new AnimationData("majestic_animations_props", "shake_dance", 1, looped: true, allowSprint: false, 0, "shake_it_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("shake_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("shake_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.IslandVibes",
				new AnimationData("majestic_animations_props", "ukulele_dance", 1, looped: true, allowSprint: false, 0, "island_vibes", new List<AnimationPropsData>
				{
					new AnimationPropsData("ukulele_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SnareSolo",
				new AnimationData("majestic_animations_props", "snare_solo_player", 1, looped: true, allowSprint: false, 500, "snare_solo", new List<AnimationPropsData>
				{
					new AnimationPropsData("snare_solo", "majestic_animations_props", "snare_solo", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RockOut",
				new AnimationData("majestic_animations_props", "rock_out_player", 1, looped: true, allowSprint: false, 500, "rock_out", new List<AnimationPropsData>
				{
					new AnimationPropsData("guitar_walk", "majestic_animations_props", "rock_out", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilOctane",
				new AnimationData("majestic_animations_props", "rhyme_lock_player", 33, looped: true, allowSprint: false, 0, "lil_octane", new List<AnimationPropsData>
				{
					new AnimationPropsData("rhyme_lock", "majestic_animations_props", "rhyme_lock", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Unicycle",
				new AnimationData("majestic_animations_props", "unicycle_gadget_player", 33, looped: true, allowSprint: false, 0, "unicycle", new List<AnimationPropsData>
				{
					new AnimationPropsData("unicycle_gadget", "majestic_animations_props", "unicycle_gadget", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BannerWaves",
				new AnimationData("majestic_animations_props", "banner_flag_player", 1, looped: true, allowSprint: false, 500, "mp_flag_wave", new List<AnimationPropsData>
				{
					new AnimationPropsData("banner_flag_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_flag_majestic", "", "", 36029, new Vector3(0.0, 0.0, 1.65), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BloominBouquet",
				new AnimationData("majestic_animations_props", "bouquet_hat_player", 0, looped: false, allowSprint: false, 0, "bloomin_bouquet", new List<AnimationPropsData>
				{
					new AnimationPropsData("bouquet_hat", "majestic_animations_props", "bouquet_hat", 57005, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("bouquet_main", "majestic_animations_props", "bouquet_hat", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilMonster",
				new AnimationData("majestic_animations_props", "car_lifted_player", 33, looped: true, allowSprint: false, 0, "lil_monster", new List<AnimationPropsData>
				{
					new AnimationPropsData("car_lifted", "majestic_animations_props", "car_lifted", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GuitarWalk",
				new AnimationData("majestic_animations_props", "guitar_walk_player", 1, looped: true, allowSprint: false, 500, "guitar_walk", new List<AnimationPropsData>
				{
					new AnimationPropsData("guitar_walk", "majestic_animations_props", "guitar_walk", 18905, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BestMates",
				new AnimationData("majestic_animations_6", "best_mates", 1, looped: true, allowSprint: false, 0, "best_mates")
			},
			{
				"animations.list.OnYourMarks",
				new AnimationData("majestic_animations_6", "on_your_marks", 0, looped: false, allowSprint: false, 500, "on_your_marks")
			},
			{
				"animations.list.LaidBackShuffle",
				new AnimationData("majestic_animations_6", "laid_back_shuffle", 1, looped: true, allowSprint: false, 500, "laid_back_shuffle")
			},
			{
				"animations.list.ThePolloDance",
				new AnimationData("majestic_animations_6", "pollo_dance", 1, looped: true, allowSprint: false, 0, "pollo_dance")
			},
			{
				"animations.list.Scenario",
				new AnimationData("majestic_animations_6", "scenario", 1, looped: true, allowSprint: false, 0, "scenario")
			},
			{
				"animations.list.BuckleUp",
				new AnimationData("majestic_animations_6", "buckle_up", 1, looped: true, allowSprint: false, 500, "buckle_up")
			},
			{
				"animations.list.ItsComplicated",
				new AnimationData("majestic_animations_6", "its_complicated", 1, looped: true, allowSprint: false, 500, "its_complicated")
			},
			{
				"animations.list.FreedomWheels",
				new AnimationData("majestic_animations_6", "freedom_wheels", 1, looped: true, allowSprint: false, 500, "freedom_wheels")
			},
			{
				"animations.list.EverybodyLovesMe",
				new AnimationData("majestic_animations_6", "everybody_loves_me", 1, looped: true, allowSprint: false, 500, "everybody_loves_me")
			},
			{
				"animations.list.Pirouette",
				new AnimationData("majestic_animations_6", "pirouette", 1, looped: true, allowSprint: false, 0, "pirouette")
			},
			{
				"animations.list.LazerBlast",
				new AnimationData("majestic_animations_6", "lazer_blast", 1, looped: true, allowSprint: false, 500, "lazer_blast")
			},
			{
				"animations.list.Poki",
				new AnimationData("majestic_animations_6", "poki", 1, looped: true, allowSprint: false, 0, "poki")
			},
			{
				"animations.list.Leapin",
				new AnimationData("majestic_animations_6", "leapin", 1, looped: true, allowSprint: false, 500, "leapin")
			},
			{
				"animations.list.WellRounded",
				new AnimationData("majestic_animations_6", "well_rounded", 1, looped: true, allowSprint: false, 500, "well_rounded")
			},
			{
				"animations.list.Flux",
				new AnimationData("majestic_animations_6", "flux", 1, looped: true, allowSprint: false, 500, "flux")
			},
			{
				"animations.list.Whirlwind",
				new AnimationData("majestic_animations_6", "whirlwind", 1, looped: true, allowSprint: false, 500, "whirlwind")
			},
			{
				"animations.list.Jamboree",
				new AnimationData("majestic_animations_6", "jamboree", 1, looped: true, allowSprint: false, 500, "jamboree")
			},
			{
				"animations.list.SlapHappy",
				new AnimationData("majestic_animations_6", "slap_happy", 1, looped: true, allowSprint: false, 500, "slap_happy")
			},
			{
				"animations.list.DreamFeet",
				new AnimationData("majestic_animations_6", "dream_feet", 1, looped: true, allowSprint: false, 500, "dream_feet")
			},
			{
				"animations.list.Switchstep",
				new AnimationData("majestic_animations_6", "switchstep", 1, looped: true, allowSprint: false, 500, "switchstep")
			},
			{
				"animations.list.Glitter",
				new AnimationData("majestic_animations_6", "glitter", 1, looped: true, allowSprint: false, 0, "glitter")
			},
			{
				"animations.list.SugarRush",
				new AnimationData("majestic_animations_6", "sugar_rush", 1, looped: true, allowSprint: false, 500, "sugar_rush")
			},
			{
				"animations.list.Twist",
				new AnimationData("majestic_animations_6", "twist", 1, looped: true, allowSprint: false, 500, "twist")
			},
			{
				"animations.list.Howl",
				new AnimationData("majestic_animations_6", "howl", 0, looped: false, allowSprint: false, 0, "howl")
			},
			{
				"animations.list.CrazyFeet",
				new AnimationData("majestic_animations_6", "crazy_feet", 1, looped: true, allowSprint: false, 500, "crazy_feet")
			},
			{
				"animations.list.HotMarat",
				new AnimationData("majestic_animations_6", "hot_marat", 1, looped: true, allowSprint: false, 500, "hot_marat")
			},
			{
				"animations.list.ShowStopper",
				new AnimationData("majestic_animations_6", "show_stopper", 1, looped: true, allowSprint: false, 500, "show_stopper")
			},
			{
				"animations.list.Boneless",
				new AnimationData("majestic_animations_6", "boneless", 1, looped: true, allowSprint: false, 500, "boneless")
			},
			{
				"animations.list.PopLock",
				new AnimationData("majestic_animations_6", "pop_lock", 1, looped: true, allowSprint: false, 500, "pop_lock")
			},
			{
				"animations.list.Steady",
				new AnimationData("majestic_animations_6", "steady", 1, looped: true, allowSprint: false, 500, "steady")
			},
			{
				"animations.list.Shimmer",
				new AnimationData("majestic_animations_6", "shimmer", 1, looped: true, allowSprint: false, 500, "shimmer")
			},
			{
				"animations.list.Springy",
				new AnimationData("majestic_animations_6", "springy", 1, looped: true, allowSprint: false, 500, "springy")
			},
			{
				"animations.list.FreeFlow",
				new AnimationData("majestic_animations_6", "free_flow", 1, looped: true, allowSprint: false, 500, "free_flow")
			},
			{
				"animations.list.Conga",
				new AnimationData("majestic_animations_6", "conga", 1, looped: true, allowSprint: false, 500, "conga")
			},
			{
				"animations.list.DeepEnd",
				new AnimationData("majestic_animations_6", "deep_end", 1, looped: true, allowSprint: false, 0, "deep_end")
			},
			{
				"animations.list.Pumpernickel",
				new AnimationData("majestic_animations_6", "pumpernickel", 1, looped: true, allowSprint: false, 500, "pumpernickel")
			},
			{
				"animations.list.Jubilation",
				new AnimationData("majestic_animations_6", "jubilation", 1, looped: true, allowSprint: false, 500, "jubilation")
			},
			{
				"animations.list.Jaywalking",
				new AnimationData("majestic_animations_6", "jaywalking", 1, looped: true, allowSprint: false, 500, "jaywalking")
			},
			{
				"animations.list.PeaceOut",
				new AnimationData("majestic_animations_6", "peace_out", 0, looped: false, allowSprint: false, 500, "peace_out")
			},
			{
				"animations.list.Hype",
				new AnimationData("majestic_animations_6", "hype", 1, looped: true, allowSprint: false, 500, "hype")
			},
			{
				"animations.list.OrangeJustice",
				new AnimationData("majestic_animations_6", "orange_justice", 1, looped: true, allowSprint: false, 0, "orange_justice")
			},
			{
				"animations.list.SwipeIt",
				new AnimationData("majestic_animations_6", "swipe_it", 1, looped: true, allowSprint: false, 500, "swipe_it")
			},
			{
				"animations.list.JumpAround",
				new AnimationData("majestic_animations_7", "jump_around", 33, looped: true, allowSprint: false, 500, "jump_around")
			},
			{
				"animations.list.MonsterMash",
				new AnimationData("majestic_animations_7", "monster_mash", 1, looped: true, allowSprint: false, 500, "monster_mash")
			},
			{
				"animations.list.FeelTheFlow",
				new AnimationData("majestic_animations_7", "feel_the_flow", 1, looped: true, allowSprint: false, 500, "feel_the_flow")
			},
			{
				"animations.list.Copines",
				new AnimationData("majestic_animations_7", "copines", 1, looped: true, allowSprint: false, 500, "copines")
			},
			{
				"animations.list.JiggleJiggle",
				new AnimationData("majestic_animations_7", "jiggle", 1, looped: true, allowSprint: false, 500, "jiggle")
			},
			{
				"animations.list.ForgetMeNot",
				new AnimationData("majestic_animations_7", "forget_me", 1, looped: true, allowSprint: false, 500, "forget_me_not")
			},
			{
				"animations.list.DrippinFlavor",
				new AnimationData("majestic_animations_7", "chilled", 1, looped: true, allowSprint: false, 500, "drippin_flavor")
			},
			{
				"animations.list.Distraction",
				new AnimationData("majestic_animations_7", "distraction", 1, looped: true, allowSprint: false, 500, "distraction")
			},
			{
				"animations.list.UCantCMe",
				new AnimationData("majestic_animations_7", "ucan_cme", 0, looped: false, allowSprint: false, 500, "ucan_cme")
			},
			{
				"animations.list.TacoTime",
				new AnimationData("majestic_animations_props", "taco_time", 1, looped: true, allowSprint: false, 0, "taco_time", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_taco_01", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_taco_01", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Snowshaker",
				new AnimationData("majestic_animations_props_2", "snowglobe", 0, looped: false, allowSprint: false, 0, "snowglobe", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snowglobe_prop", "majestic_animations_props_2", "snowglobe_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_snowflake", "majestic_animations_props_2", "snowflake", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RideAlong",
				new AnimationData("majestic_animations_props_2", "mj_sleigh_player", 33, looped: true, allowSprint: false, 0, "ride_along", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sleigh_dlc", "majestic_animations_props_2", "mj_sleigh_dlc", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_sleigh", "majestic_animations_props_2", "mj_sleigh", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SingAlong",
				new AnimationData("majestic_animations_props_2", "sing_along_player", 1, looped: true, allowSprint: false, 0, "sing_along_1", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sing_along", "majestic_animations_props_2", "sing_along_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_snowflake", "majestic_animations_props_2", "snowflake_2", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_2", "sing_along_player", 1, looped: true, allowSprint: false, 0, "sing_along_2", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_sing_along", "majestic_animations_props_2", "sing_along_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
						new AnimationPropsData("mj_snowflake", "majestic_animations_props_2", "snowflake_2", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "sing_along_player", 1, looped: true, allowSprint: false, 0, "sing_along_3", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_sing_along", "majestic_animations_props_2", "sing_along_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
						new AnimationPropsData("mj_snowflake", "majestic_animations_props_2", "snowflake_2", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "sing_along_player", 1, looped: true, allowSprint: false, 0, "sing_along_3", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_sing_along", "majestic_animations_props_2", "sing_along_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
						new AnimationPropsData("mj_snowflake", "majestic_animations_props_2", "snowflake_2", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.Unwrapped",
				new AnimationData("majestic_animations_props_2", "unwrapped_player", 0, looped: false, allowSprint: false, 0, "unwrapped", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_unwrapped_prop", "majestic_animations_props_2", "unwrapped_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DoubleUp",
				new AnimationData("majestic_animations_7", "double_up", 1, looped: true, allowSprint: false, 500, "double_up", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "double_up", 1, looped: true)
				})
			},
			{
				"animations.list.Sway",
				new AnimationData("majestic_animations_7", "sway_1", 1, looped: true, allowSprint: false, 500, "sway", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "sway_2", 1, looped: true)
				})
			},
			{
				"animations.list.ItsDynamite",
				new AnimationData("majestic_animations_7", "its_dynamite", 1, looped: true, allowSprint: false, 500, "its_dynamite", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_7", "its_dynamite", 1, looped: true)
				})
			},
			{
				"animations.list.MaYaHi",
				new AnimationData("majestic_animations_props_2", "mayahi_player", 1, looped: true, allowSprint: false, 0, "mayahi", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mayahi_prop", "majestic_animations_props_2", "mayahi_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.JugBand",
				new AnimationData("majestic_animations_props_2", "jug", 1, looped: true, allowSprint: false, 0, "jug_1", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_jug", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_2", "fiddle_player", 1, looped: true, allowSprint: false, 0, "jug_2", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_fiddle", "majestic_animations_props_2", "fiddle_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "banjo_player", 1, looped: true, allowSprint: false, 0, "jug_3", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_banjo", "majestic_animations_props_2", "banjo_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "guitar_player", 1, looped: true, allowSprint: false, 0, "jug_4", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_guitar", "majestic_animations_props_2", "guitar_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.GetSchwifty",
				new AnimationData("majestic_animations_props_2", "get_swifty_1", 1, looped: true, allowSprint: false, 500, "get_swifty", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_get_swifty_micro", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_2", "get_swifty_2", 1, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_get_swifty_tambourine", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.ShantyForASquad",
				new AnimationData("majestic_animations_props_2", "shanty", 33, looped: true, allowSprint: false, 0, "shanty_1", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_shanty", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_2", "shanty", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_shanty", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "shanty", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_shanty", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_2", "shanty", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_shanty", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.LilPrancer",
				new AnimationData("majestic_animations_props_2", "prancer_player", 33, looped: true, allowSprint: false, 500, "prancer", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_prancer", "majestic_animations_props_2", "prancer_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_prancer_left", "majestic_animations_props_2", "prancer_prop_left", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_prancer_right", "majestic_animations_props_2", "prancer_prop_right", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SlalomStyle",
				new AnimationData("majestic_animations_props_2", "slalom_player", 33, looped: true, allowSprint: false, 500, "slalom", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_slalom", "majestic_animations_props_2", "slalom_prop_left", 2108, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_slalom", "majestic_animations_props_2", "slalom_prop_right", 20781, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BounceWitIt",
				new AnimationData("majestic_animations_7", "bounce_wit_it", 1, looped: true, allowSprint: false, 500, "bounce_wit_it")
			},
			{
				"animations.list.DanceMonkey",
				new AnimationData("majestic_animations_7", "dance_monkey", 1, looped: true, allowSprint: false, 0, "dance_monkey")
			},
			{
				"animations.list.SideShuffle",
				new AnimationData("majestic_animations_8", "side_shuffle", 1, looped: true, allowSprint: false, 500, "side_shuffle")
			},
			{
				"animations.list.Flapper",
				new AnimationData("majestic_animations_8", "flapper", 1, looped: true, allowSprint: false, 0, "flapper")
			},
			{
				"animations.list.Vibin",
				new AnimationData("majestic_animations_8", "vibin", 1, looped: true, allowSprint: false, 500, "vibin")
			},
			{
				"animations.list.TheRobot",
				new AnimationData("majestic_animations_8", "the_robot", 1, looped: true, allowSprint: false, 500, "the_robot")
			},
			{
				"animations.list.GrooveJam",
				new AnimationData("majestic_animations_8", "groove_jam", 1, looped: true, allowSprint: false, 500, "groove_jam")
			},
			{
				"animations.list.Flamenco",
				new AnimationData("majestic_animations_8", "flamenco", 1, looped: true, allowSprint: false, 0, "flamenco")
			},
			{
				"animations.list.TheRickDance",
				new AnimationData("majestic_animations_8", "rick_dance", 1, looped: true, allowSprint: false, 500, "rick_dance")
			},
			{
				"animations.list.Crackdown",
				new AnimationData("majestic_animations_8", "crackdown", 1, looped: true, allowSprint: false, 0, "crackdown")
			},
			{
				"animations.list.PrimoMoves",
				new AnimationData("majestic_animations_8", "primo_moves", 1, looped: true, allowSprint: false, 500, "primo_moves")
			},
			{
				"animations.list.Balletic",
				new AnimationData("majestic_animations_8", "balletic", 1, looped: true, allowSprint: false, 500, "balletic")
			},
			{
				"animations.list.InfiniteDab",
				new AnimationData("majestic_animations_8", "infinite_dab", 1, looped: true, allowSprint: false, 0, "infinite_dab")
			},
			{
				"animations.list.HandSignals",
				new AnimationData("majestic_animations_8", "hand_signals", 0, looped: false, allowSprint: false, 0, "hand_signals")
			},
			{
				"animations.list.FancyFeet",
				new AnimationData("majestic_animations_8", "fancy_feet", 1, looped: true, allowSprint: false, 500, "fancy_feet")
			},
			{
				"animations.list.CleanGroove",
				new AnimationData("majestic_animations_8", "clean_groove", 1, looped: true, allowSprint: false, 500, "clean_groove")
			},
			{
				"animations.list.OldSchool",
				new AnimationData("majestic_animations_8", "old_school", 1, looped: true, allowSprint: false, 500, "old_school")
			},
			{
				"animations.list.Intdroducing",
				new AnimationData("majestic_animations_8", "introducing", 1, looped: true, allowSprint: false, 500, "introducing")
			},
			{
				"animations.list.SkaStraTerrestrial",
				new AnimationData("majestic_animations_8", "terrestrial", 1, looped: true, allowSprint: false, 500, "terrestrial")
			},
			{
				"animations.list.YoureAwesome",
				new AnimationData("majestic_animations_8", "youre_awesome", 0, looped: false, allowSprint: false, 500, "youre_awesome")
			},
			{
				"animations.list.CluckStrut",
				new AnimationData("majestic_animations_8", "cluck_strut", 1, looped: true, allowSprint: false, 500, "cluck_strut")
			},
			{
				"animations.list.Slitherin",
				new AnimationData("majestic_animations_8", "slitherin", 1, looped: true, allowSprint: false, 500, "slitherin")
			},
			{
				"animations.list.ItsGoTime",
				new AnimationData("majestic_animations_8", "its_go_time", 1, looped: true, allowSprint: false, 500, "its_go_time")
			},
			{
				"animations.list.GetFunky",
				new AnimationData("majestic_animations_8", "get_funky", 1, looped: true, allowSprint: false, 500, "get_funky")
			},
			{
				"animations.list.NanaNana",
				new AnimationData("majestic_animations_8", "nana_nana", 1, looped: true, allowSprint: false, 500, "nana_nana")
			},
			{
				"animations.list.SideHustle",
				new AnimationData("majestic_animations_8", "side_hustle", 1, looped: true, allowSprint: false, 500, "side_hustle")
			},
			{
				"animations.list.Droop",
				new AnimationData("majestic_animations_8", "droop", 1, looped: true, allowSprint: false, 500, "droop")
			},
			{
				"animations.list.MashedPotato",
				new AnimationData("majestic_animations_8", "mashed_potato", 1, looped: true, allowSprint: false, 500, "mashed_potato")
			},
			{
				"animations.list.Verve",
				new AnimationData("majestic_animations_8", "verve", 1, looped: true, allowSprint: false, 500, "verve")
			},
			{
				"animations.list.Gloss",
				new AnimationData("majestic_animations_8", "gloss", 1, looped: true, allowSprint: false, 500, "gloss")
			},
			{
				"animations.list.MyIdol",
				new AnimationData("majestic_animations_8", "my_idol", 1, looped: true, allowSprint: false, 500, "my_idol")
			},
			{
				"animations.list.PawsClaws",
				new AnimationData("majestic_animations_9", "paws_claws", 1, looped: true, allowSprint: false, 500, "paws_claws")
			},
			{
				"animations.list.RunningMan",
				new AnimationData("majestic_animations_9", "running_man", 1, looped: true, allowSprint: false, 500, "running_man")
			},
			{
				"animations.list.LivingLarge",
				new AnimationData("majestic_animations_9", "living_large", 1, looped: true, allowSprint: false, 500, "living_large")
			},
			{
				"animations.list.Hootenanny",
				new AnimationData("majestic_animations_9", "hootenanny", 1, looped: true, allowSprint: false, 500, "hootenanny")
			},
			{
				"animations.list.DirtbikeChallenge",
				new AnimationData("majestic_animations_9", "dirtbike_challenge", 1, looped: true, allowSprint: false, 500, "dirtbike_challenge")
			},
			{
				"animations.list.LunarParty",
				new AnimationData("majestic_animations_9", "lunar_party", 1, looped: true, allowSprint: false, 0, "lunar_party")
			},
			{
				"animations.list.TheLook",
				new AnimationData("majestic_animations_9", "the_look", 1, looped: true, allowSprint: false, 500, "the_look")
			},
			{
				"animations.list.Revel",
				new AnimationData("majestic_animations_9", "revel", 1, looped: true, allowSprint: false, 500, "revel")
			},
			{
				"animations.list.ImDiamond",
				new AnimationData("majestic_animations_9", "im_diamond", 1, looped: true, allowSprint: false, 500, "im_diamond")
			},
			{
				"animations.list.Hitchhiker",
				new AnimationData("majestic_animations_9", "hitchhiker", 1, looped: true, allowSprint: false, 500, "hitchhiker")
			},
			{
				"animations.list.Waterworks",
				new AnimationData("majestic_animations_9", "waterworks", 1, looped: true, allowSprint: false, 0, "waterworks")
			},
			{
				"animations.list.PickItUp",
				new AnimationData("majestic_animations_9", "pick_it_up", 1, looped: true, allowSprint: false, 500, "pick_it_up")
			},
			{
				"animations.list.CaliforniaGurls",
				new AnimationData("majestic_animations_9", "california_gurls", 1, looped: true, allowSprint: false, 0, "california_gurls")
			},
			{
				"animations.list.BBoomBBoom",
				new AnimationData("majestic_animations_9", "bboom_bboom", 1, looped: true, allowSprint: false, 0, "bboom_bboom")
			},
			{
				"animations.list.HangLooseCelebration",
				new AnimationData("majestic_animations_10", "hang_loose_celebration", 1, looped: true, allowSprint: false, 500, "hang_loose_celebration")
			},
			{
				"animations.list.Tootsee",
				new AnimationData("majestic_animations_10", "tootsee", 1, looped: true, allowSprint: false, 0, "tootsee")
			},
			{
				"animations.list.TheDanceLaroi",
				new AnimationData("majestic_animations_10", "the_dance_laroi", 1, looped: true, allowSprint: false, 0, "the_dance_laroi")
			},
			{
				"animations.list.DanceOff",
				new AnimationData("majestic_animations_10", "dance_off", 1, looped: true, allowSprint: false, 500, "dance_off")
			},
			{
				"animations.list.FishyFlourish",
				new AnimationData("majestic_animations_10", "fishy_flourish", 1, looped: true, allowSprint: false, 500, "fishy_flourish")
			},
			{
				"animations.list.Freestylin",
				new AnimationData("majestic_animations_10", "freestylin", 1, looped: true, allowSprint: false, 500, "freestylin")
			},
			{
				"animations.list.Glyphic",
				new AnimationData("majestic_animations_10", "glyphic", 1, looped: true, allowSprint: false, 500, "glyphic")
			},
			{
				"animations.list.Fandangle",
				new AnimationData("majestic_animations_10", "fandalangle", 1, looped: true, allowSprint: false, 500, "fandalangle")
			},
			{
				"animations.list.MarshWalk",
				new AnimationData("majestic_animations_10", "marsh_walk", 1, looped: true, allowSprint: false, 500, "marsh_walk")
			},
			{
				"animations.list.LazyShuffle",
				new AnimationData("majestic_animations_10", "lazy_shuffle", 1, looped: true, allowSprint: false, 500, "lazy_shuffle")
			},
			{
				"animations.list.Backstroke",
				new AnimationData("majestic_animations_10", "backstroke", 1, looped: true, allowSprint: false, 500, "backstroke")
			},
			{
				"animations.list.CrissCross",
				new AnimationData("majestic_animations_10", "criss_cross", 1, looped: true, allowSprint: false, 0, "criss_cross")
			},
			{
				"animations.list.PartyHips",
				new AnimationData("majestic_animations_10", "party_hips", 1, looped: true, allowSprint: false, 0, "party_hips")
			},
			{
				"animations.list.LlamaConga",
				new AnimationData("majestic_animations_10", "llama_conga", 1, looped: true, allowSprint: false, 500, "llama_conga")
			},
			{
				"animations.list.JumpingJacks",
				new AnimationData("majestic_animations_10", "jumping_jacks", 1, looped: true, allowSprint: false, 500, "jumping_jacks")
			},
			{
				"animations.list.Shout",
				new AnimationData("majestic_animations_10", "shout", 1, looped: true, allowSprint: false, 0, "shout", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_10", "shout", 1, looped: true),
					new AnimationData("majestic_animations_10", "shout", 1, looped: true)
				})
			},
			{
				"animations.list.Yay",
				new AnimationData("majestic_animations_10", "yay", 1, looped: true, allowSprint: false, 500, "yay")
			},
			{
				"animations.list.Forever",
				new AnimationData("majestic_animations_9", "forever", 1, looped: true, allowSprint: false, 500, "forever")
			},
			{
				"animations.list.TheMagicBomb",
				new AnimationData("majestic_animations_10", "the_magic_bomb", 1, looped: true, allowSprint: false, 0, "the_magic_bomb")
			},
			{
				"animations.list.RollNRock",
				new AnimationData("majestic_animations_10", "roll_n_rock", 1, looped: true, allowSprint: false, 0, "roll_n_rock")
			},
			{
				"animations.list.WarmUp",
				new AnimationData("majestic_animations_11", "warm_up", 1, looped: true, allowSprint: false, 500, "warm_up")
			},
			{
				"animations.list.GunslingerSmokeshow",
				new AnimationData("majestic_animations_11", "gungslinger_smokeshow", 1, looped: true, allowSprint: false, 500, "gunslinger_smokeshow")
			},
			{
				"animations.list.SweetShot",
				new AnimationData("majestic_animations_11", "sweet_shot", 1, looped: true, allowSprint: false, 500, "sweet_shot")
			},
			{
				"animations.list.VibrantVibin",
				new AnimationData("majestic_animations_11", "vibrant_vibin", 1, looped: true, allowSprint: false, 500, "vibrant_vibin")
			},
			{
				"animations.list.KoiDance",
				new AnimationData("majestic_animations_11", "koi_dance", 1, looped: true, allowSprint: false, 500, "koi_dance")
			},
			{
				"animations.list.TheQuickStyle",
				new AnimationData("majestic_animations_11", "quick_style", 1, looped: true, allowSprint: false, 500, "quick_style")
			},
			{
				"animations.list.MadeYouLook",
				new AnimationData("majestic_animations_11", "made_you_look", 1, looped: true, allowSprint: false, 500, "made_you_look")
			},
			{
				"animations.list.AskMe",
				new AnimationData("majestic_animations_11", "ask_me", 1, looped: true, allowSprint: false, 500, "ask_me")
			},
			{
				"animations.list.Komarovo",
				new AnimationData("majestic_animations_props_3", "atomic_synth_player", 1, looped: true, allowSprint: false, 0, "atomic_synth", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_atomic_synth", "majestic_animations_props_3", "atomic_synth_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Sleds",
				new AnimationData("majestic_animations_props_2", "sled_player", 33, looped: true, allowSprint: false, 500, "sleds", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sleigh_custom", "majestic_animations_props_2", "sled_prop", 0, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RingItOn",
				new AnimationData("majestic_animations_props_3", "ring_it_on", 1, looped: true, allowSprint: false, 0, "ring_it_on", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_bell_ring_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_bell_ring_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Boomin",
				new AnimationData("majestic_animations_props_3", "boombox_player", 1, looped: true, allowSprint: false, 0, "boomin", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_boombox_01", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BootsNCats",
				new AnimationData("majestic_animations_props_3", "boots_n_cats_player", 1, looped: true, allowSprint: false, 500, "boots_and_cats", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_microphone_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Rage",
				new AnimationData("majestic_animations_props_3", "mic_stand_player", 1, looped: true, allowSprint: false, 500, "rage", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mic_stand", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.IDeclare",
				new AnimationData("majestic_animations_props_3", "declare", 49, looped: true, allowSprint: false, 0, "declare", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_declare_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RocketRodeo",
				new AnimationData("majestic_animations_props_3", "rocket_rodeo_player", 33, looped: true, allowSprint: false, 0, "rocket_rodeo", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_rocket_rodeo", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DrumMajor",
				new AnimationData("majestic_animations_props_3", "drum_major_player", 1, looped: true, allowSprint: false, 0, "drum_major", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_drum_major_stick", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PumpItUp",
				new AnimationData("majestic_animations_props_3", "pump_it_up", 1, looped: true, allowSprint: false, 500, "pump_it_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_pump_mask", "", "", 12844, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CheerUp",
				new AnimationData("majestic_animations_props_3", "cheer_up", 1, looped: true, allowSprint: false, 0, "cheer_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cheer_up_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_cheer_up_prop", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.EmpressFanDance",
				new AnimationData("majestic_animations_props_3", "empress_fan_dance", 1, looped: true, allowSprint: false, 500, "empress_fan_dance", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_declare_prop", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ManeraMir",
				new AnimationData("majestic_animations_dances_1", "manera", 1, looped: true, allowSprint: false, 0, "manera_mir")
			},
			{
				"animations.list.AirShredder",
				new AnimationData("majestic_animations_11", "air_shredder", 1, looped: true, allowSprint: false, 500, "air_shredder")
			},
			{
				"animations.list.CrazyBoy",
				new AnimationData("majestic_animations_11", "crazy_boy", 1, looped: true, allowSprint: false, 500, "crazy_boy")
			},
			{
				"animations.list.Fishin",
				new AnimationData("majestic_animations_11", "fishin", 33, looped: true, allowSprint: false, 500, "fishin")
			},
			{
				"animations.list.NinjaStyle",
				new AnimationData("majestic_animations_11", "ninja_style", 1, looped: true, allowSprint: false, 500, "ninja_style")
			},
			{
				"animations.list.TheWorm",
				new AnimationData("majestic_animations_11", "the_worm", 1, looped: true, allowSprint: false, 500, "the_worm")
			},
			{
				"animations.list.Wiggle",
				new AnimationData("majestic_animations_11", "wiggle", 1, looped: true, allowSprint: false, 0, "wiggle")
			},
			{
				"animations.list.StarPower",
				new AnimationData("majestic_animations_11", "star_power", 1, looped: true, allowSprint: false, 500, "star_power")
			},
			{
				"animations.list.Rambunctious",
				new AnimationData("majestic_animations_12", "rambunctious", 1, looped: true, allowSprint: false, 500, "rambunctious")
			},
			{
				"animations.list.Rawr",
				new AnimationData("majestic_animations_12", "rawr", 0, looped: true, allowSprint: false, 500, "rawr")
			},
			{
				"animations.list.FastFeet",
				new AnimationData("majestic_animations_12", "fast_feet", 1, looped: true, allowSprint: false, 500, "fast_feet")
			},
			{
				"animations.list.Capoeira",
				new AnimationData("majestic_animations_12", "capoeira", 1, looped: true, allowSprint: false, 500, "capoeira")
			},
			{
				"animations.list.Bobbin",
				new AnimationData("majestic_animations_12", "bobbin", 1, looped: true, allowSprint: false, 500, "bobbin")
			},
			{
				"animations.list.Overdrive",
				new AnimationData("majestic_animations_12", "overdrive", 1, looped: true, allowSprint: false, 500, "overdrive")
			},
			{
				"animations.list.Fanciful",
				new AnimationData("majestic_animations_12", "fanciful", 33, looped: true, allowSprint: false, 500, "fanciful")
			},
			{
				"animations.list.BunnyHop",
				new AnimationData("majestic_animations_12", "bunny_hop", 33, looped: true, allowSprint: false, 500, "bunny_hop")
			},
			{
				"animations.list.NoSweat",
				new AnimationData("majestic_animations_12", "no_sweat", 1, looped: true, allowSprint: false, 500, "no_sweat")
			},
			{
				"animations.list.WindmillFloss",
				new AnimationData("majestic_animations_12", "windmill_floss", 1, looped: true, allowSprint: false, 500, "windmill_floss")
			},
			{
				"animations.list.SwoleCat",
				new AnimationData("majestic_animations_12", "swole_cat", 1, looped: true, allowSprint: false, 500, "swole_cat")
			},
			{
				"animations.list.HeadBanger",
				new AnimationData("majestic_animations_12", "head_banger", 1, looped: true, allowSprint: false, 0, "head_banger")
			},
			{
				"animations.list.GetLoose",
				new AnimationData("majestic_animations_12", "get_loose", 1, looped: true, allowSprint: false, 0, "get_loose")
			},
			{
				"animations.list.Bully",
				new AnimationData("majestic_animations_12", "bully", 1, looped: true, allowSprint: false, 500, "bully")
			},
			{
				"animations.list.BringItAround",
				new AnimationData("majestic_animations_12", "bring_it_around", 1, looped: true, allowSprint: false, 0, "bring_it_around")
			},
			{
				"animations.list.SquareUp",
				new AnimationData("majestic_animations_12", "square_up", 1, looped: true, allowSprint: false, 500, "square_up")
			},
			{
				"animations.list.WithoutYou",
				new AnimationData("majestic_animations_12", "without_you", 1, looped: true, allowSprint: false, 500, "without_you")
			},
			{
				"animations.list.RunItDown",
				new AnimationData("majestic_animations_12", "run_it_down", 1, looped: true, allowSprint: false, 500, "run_it_down")
			},
			{
				"animations.list.Goated",
				new AnimationData("majestic_animations_12", "goated", 1, looped: true, allowSprint: false, 500, "goated")
			},
			{
				"animations.list.CelebrateMe",
				new AnimationData("majestic_animations_12", "celebrate_me", 1, looped: true, allowSprint: false, 500, "celebrate_me")
			},
			{
				"animations.list.PayItOff",
				new AnimationData("majestic_animations_12", "pay_it_off", 1, looped: true, allowSprint: false, 500, "pay_it_off")
			},
			{
				"animations.list.FastFlex",
				new AnimationData("majestic_animations_12", "fast_flex", 1, looped: true, allowSprint: false, 500, "fast_flex")
			},
			{
				"animations.list.GetOutOfYourMind",
				new AnimationData("majestic_animations_12", "get_out_of_your_mind", 1, looped: true, allowSprint: false, 500, "get_out_of_your_mind")
			},
			{
				"animations.list.LitDance",
				new AnimationData("majestic_animations_dances_1", "lit_dance", 1, looped: true, allowSprint: false, 0, "lit_dance")
			},
			{
				"animations.list.TakeTheElf",
				new AnimationData("majestic_animations_props_7", "take_the_elf", 1, looped: true, allowSprint: false, 0, "take_the_elf", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_nw_bell", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SnowDay",
				new AnimationData("majestic_animations_props_7", "snowman_player", 0, looped: false, allowSprint: false, 0, "snowman", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snowman_prop", "majestic_animations_props_7", "snowman_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ChoiceKnit",
				new AnimationData("majestic_animations_props_6", "choice_knit_player", 0, looped: false, allowSprint: false, 0, "choice_knit", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_choice_knit", "majestic_animations_props_6", "choice_knit_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ShaolinSip",
				new AnimationData("majestic_animations_props_6", "shaolin_sip", 1, looped: true, allowSprint: false, 0, "shaolin_sip", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_shaolin_sip", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilTreat",
				new AnimationData("majestic_animations_props_6", "treat_player", 33, looped: true, allowSprint: false, 0, "treat", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_treat", "majestic_animations_props_6", "treat_prop", 35502, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Sparkler",
				new AnimationData("majestic_animations_props_6", "sparkler", 49, looped: true, allowSprint: false, 0, "sparkler", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sparkler", "majestic_animations_props_6", "sparkler_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TelekenetikCookies",
				new AnimationData("majestic_animations_props_6", "telekinetic_player", 0, looped: false, allowSprint: false, 0, "telekinetic", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_telekinetic", "majestic_animations_props_6", "telekinetic_prop", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TangerineJuggling",
				new AnimationData("majestic_animations_props_6", "tangerine_player", 49, looped: true, allowSprint: false, 0, "tangerine", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_tangerine", "majestic_animations_props_6", "tangerine_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.HeartAttach",
				new AnimationData("majestic_animations_props_7", "heart_attach_player", 0, looped: false, allowSprint: false, 0, "heart_attach", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_heart_attach", "majestic_animations_props_7", "heart_attach_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.OmgILoveIt",
				new AnimationData("majestic_animations_props_7", "omg_love_player", 1, looped: true, allowSprint: false, 0, "omg_i_love_it", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_omg_love", "majestic_animations_props_7", "omg_love_prop", 31086, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PlanetaryVibe",
				new AnimationData("majestic_animations_13", "planetary_vibe", 1, looped: true, allowSprint: false, 500, "planetary_vibe")
			},
			{
				"animations.list.PumpMeUp",
				new AnimationData("majestic_animations_13", "pump_me_up", 1, looped: true, allowSprint: false, 500, "pump_me_up")
			},
			{
				"animations.list.Headbanger2",
				new AnimationData("majestic_animations_13", "headbanger_2", 1, looped: true, allowSprint: false, 0, "headbanger_2")
			},
			{
				"animations.list.CultureFestival",
				new AnimationData("majestic_animations_13", "culture_festival", 1, looped: true, allowSprint: false, 500, "culture_festival_dance")
			},
			{
				"animations.list.BustAMove",
				new AnimationData("majestic_animations_13", "bust_a_move_1", 1, looped: true, allowSprint: false, 0, "bust_a_move", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_13", "bust_a_move_2", 1, looped: true)
				})
			},
			{
				"animations.list.BoysALiar",
				new AnimationData("majestic_animations_13", "boys_a_liar", 1, looped: true, allowSprint: false, 500, "boys_a_liar")
			},
			{
				"animations.list.Bizcochito",
				new AnimationData("majestic_animations_13", "bizcochito", 1, looped: true, allowSprint: false, 500, "bizcochito")
			},
			{
				"animations.list.NightOut",
				new AnimationData("majestic_animations_13", "night_out", 1, looped: true, allowSprint: false, 500, "night_out")
			},
			{
				"animations.list.StartItUp",
				new AnimationData("majestic_animations_13", "start_it_up", 1, looped: true, allowSprint: false, 500, "start_it_up")
			},
			{
				"animations.list.WindUp",
				new AnimationData("majestic_animations_13", "wind_up", 1, looped: true, allowSprint: false, 500, "wind_up")
			},
			{
				"animations.list.Starlit",
				new AnimationData("majestic_animations_13", "starlit", 1, looped: true, allowSprint: false, 0, "starlit")
			},
			{
				"animations.list.DomDomYesYes",
				new AnimationData("majestic_animations_dances_1", "dom_yes", 1, looped: true, allowSprint: false, 0, "dom_yes")
			},
			{
				"animations.list.IJustWannaDance",
				new AnimationData("majestic_animations_dances_1", "wanna_dance", 1, looped: true, allowSprint: false, 500, "wanna_dance")
			},
			{
				"animations.list.CalledShot",
				new AnimationData("majestic_animations_props_4", "called_shot", 1, looped: true, allowSprint: false, 500, "called_shot", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_cs_bbbat_01", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.WitchWay",
				new AnimationData("majestic_animations_props_4", "witch_way_player", 33, looped: true, allowSprint: false, 500, "witch_way", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_broom", "majestic_animations_props_4", "witch_way_prop", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("pump1_q", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Cardistry",
				new AnimationData("majestic_animations_props_4", "cardistry_player", 1, looped: true, allowSprint: false, 0, "cardistry", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cardistry", "majestic_animations_props_4", "cardistry_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TargetTraining",
				new AnimationData("majestic_animations_props_4", "target_training", 1, looped: true, allowSprint: false, 0, "targer_training", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_boxing_glove_left", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_boxing_glove_right", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_boxing_target", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_boxing_target", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KeepEmCrispy",
				new AnimationData("majestic_animations_props_4", "crispy", 1, looped: true, allowSprint: false, 0, "keep_em_crispy", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_crispy_brush", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_crispy_sneakers", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SproutOfTune",
				new AnimationData("majestic_animations_props_4", "sprout_of_tune_player", 1, looped: true, allowSprint: false, 500, "sprout_of_tune", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sprout", "majestic_animations_props_4", "sprout_of_tune_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ClickClickFlash",
				new AnimationData("majestic_animations_props_4", "click_click_flash", 1, looped: true, allowSprint: false, 0, "click_click_flash", new List<AnimationPropsData>
				{
					new AnimationPropsData("ch_prop_ch_phone_ing_01a", "", "", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PonyUp",
				new AnimationData("majestic_animations_props_4", "pony_up", 1, looped: true, allowSprint: false, 0, "pony_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("h4_prop_battle_hobby_horse", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KissKiss",
				new AnimationData("majestic_animations_props_8", "kiss_kiss", 0, looped: false, allowSprint: false, 0, "kiss_kiss", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_kiss_hearts", "majestic_animations_props_8", "kiss_kiss_prop", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.HeartSign",
				new AnimationData("majestic_animations_props_8", "heart_sign", 49, looped: true, allowSprint: false, 0, "heart_sign", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_heart_sign", "majestic_animations_props_8", "heart_sign_prop", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Ambitious",
				new AnimationData("majestic_animations_14", "ambitious", 1, looped: true, allowSprint: false, 500, "ambitious")
			},
			{
				"animations.list.BadGuy",
				new AnimationData("majestic_animations_14", "bad_guy", 1, looped: true, allowSprint: false, 0, "bad_guy")
			},
			{
				"animations.list.BoneyBounce",
				new AnimationData("majestic_animations_14", "boney_bounce", 1, looped: true, allowSprint: false, 500, "boney_bounce")
			},
			{
				"animations.list.BoodUpGroove",
				new AnimationData("majestic_animations_14", "bood_up_groove", 1, looped: true, allowSprint: false, 0, "bood_up_groove")
			},
			{
				"animations.list.Carefree",
				new AnimationData("majestic_animations_14", "carefree", 1, looped: true, allowSprint: false, 500, "carefree")
			},
			{
				"animations.list.Classy",
				new AnimationData("majestic_animations_14", "classy", 1, looped: true, allowSprint: false, 500, "classy")
			},
			{
				"animations.list.DancinDomino",
				new AnimationData("majestic_animations_14", "dancin_domino", 1, looped: true, allowSprint: false, 0, "dancin_domino")
			},
			{
				"animations.list.EvilPlan",
				new AnimationData("majestic_animations_14", "evil_plan", 1, looped: true, allowSprint: false, 0, "evil_plan")
			},
			{
				"animations.list.GoWithTheFlow",
				new AnimationData("majestic_animations_14", "go_with_the_flow", 1, looped: true, allowSprint: false, 0, "go_with_the_flow")
			},
			{
				"animations.list.Hooray",
				new AnimationData("majestic_animations_14", "hooray", 1, looped: true, allowSprint: false, 500, "hooray", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_14", "hooray", 1, looped: true),
					new AnimationData("majestic_animations_14", "hooray", 1, looped: true)
				})
			},
			{
				"animations.list.JubiSlide",
				new AnimationData("majestic_animations_14", "jubi_slide", 33, looped: true, allowSprint: false, 0, "jubi_slide")
			},
			{
				"animations.list.MakeSomeWaves",
				new AnimationData("majestic_animations_14", "make_some_waves", 1, looped: true, allowSprint: false, 500, "make_some_waves")
			},
			{
				"animations.list.NoCure",
				new AnimationData("majestic_animations_14", "no_cure", 1, looped: true, allowSprint: false, 0, "no_cure")
			},
			{
				"animations.list.PopularVibe",
				new AnimationData("majestic_animations_14", "popular_vibe", 1, looped: true, allowSprint: false, 0, "popular_vibe")
			},
			{
				"animations.list.RainCheck",
				new AnimationData("majestic_animations_14", "rain_check", 1, looped: true, allowSprint: false, 500, "rain_check")
			},
			{
				"animations.list.RealSlimShady",
				new AnimationData("majestic_animations_14", "real_slim_shady", 1, looped: true, allowSprint: false, 500, "real_slim_shady")
			},
			{
				"animations.list.Rebellious",
				new AnimationData("majestic_animations_14", "rebellious", 1, looped: true, allowSprint: false, 0, "rebellious")
			},
			{
				"animations.list.ShowYa",
				new AnimationData("majestic_animations_14", "show_ya", 1, looped: true, allowSprint: false, 500, "show_ya")
			},
			{
				"animations.list.SocialClimber",
				new AnimationData("majestic_animations_14", "social_climber", 1, looped: true, allowSprint: false, 0, "social_climber")
			},
			{
				"animations.list.SwagShuffle",
				new AnimationData("majestic_animations_14", "swag_shuffle", 1, looped: true, allowSprint: false, 500, "swag_shuffle")
			},
			{
				"animations.list.TheSquabble",
				new AnimationData("majestic_animations_14", "the_squabble", 1, looped: true, allowSprint: false, 0, "the_squabble")
			},
			{
				"animations.list.ToTheBeat",
				new AnimationData("majestic_animations_14", "to_the_beat", 1, looped: true, allowSprint: false, 0, "to_the_beat")
			},
			{
				"animations.list.YouAWinner",
				new AnimationData("majestic_animations_14", "you_a_winner", 1, looped: true, allowSprint: false, 0, "you_a_winner", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_14", "you_a_winner", 1, looped: true),
					new AnimationData("majestic_animations_14", "you_a_winner", 1, looped: true)
				})
			},
			{
				"animations.list.YouShouldSeeMeInACrown",
				new AnimationData("majestic_animations_14", "you_should_see_me_in_a_crown", 1, looped: true, allowSprint: false, 500, "you_should_see_me_in_a_crown")
			},
			{
				"animations.list.JustWannaRock",
				new AnimationData("majestic_animations_dances_1", "just_wanna_rock", 1, looped: true, allowSprint: false, 0, "wanna_rock")
			},
			{
				"animations.list.9mmGoBang",
				new AnimationData("majestic_animations_dances_1", "9mm_go_bang", 1, looped: true, allowSprint: false, 0, "9mm_go_bang")
			},
			{
				"animations.list.Expressionism",
				new AnimationData("majestic_animations_props_10", "expressionism_player", 1, looped: true, allowSprint: false, 0, "expressionism", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_expressionism", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_expressionism", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SqueezieDoesIt",
				new AnimationData("majestic_animations_props_10", "squeezie_does_it_player", 33, looped: true, allowSprint: false, 0, "squeezie", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_squeezie_does_it", "majestic_animations_props_10", "squeezie_does_it_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilSupercar",
				new AnimationData("majestic_animations_props_9", "supercar_player", 33, looped: true, allowSprint: false, 0, "lil_supercar", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_supercar", "majestic_animations_props_9", "supercar_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Squirrelly",
				new AnimationData("majestic_animations_props_10", "squirrelly_player", 0, looped: false, allowSprint: false, 0, "squirelly", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_squirrelly", "majestic_animations_props_10", "squirrelly_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ZoidbergScuttle",
				new AnimationData("majestic_animations_props_10", "zoidberg_scuttle_player", 33, looped: true, allowSprint: false, 0, "zoidberg_scuttle", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_zoidberg_scuttle_right", "majestic_animations_props_10", "zoidberg_scuttle_right", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_zoidberg_scuttle_left", "majestic_animations_props_10", "zoidberg_scuttle_left", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GGWP",
				new AnimationData("majestic_animations_props_11", "ggwp_player", 0, looped: false, allowSprint: false, 0, "ggwp", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ggwp", "majestic_animations_props_11", "ggwp_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Baller",
				new AnimationData("majestic_animations_props_10", "baller", 1, looped: true, allowSprint: false, 0, "baller", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_baller", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LookingToTheSky",
				new AnimationData("majestic_animations_custom_4", "alpha_warrior_loop", 1, looped: true, allowSprint: false, 500)
			},
			{
				"animations.list.LiveFromHaddonfield",
				new AnimationData("majestic_animations_props_12", "live_from_haddonfield_player", 49, looped: true, allowSprint: false, 500, "live_from_haddonfield", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_haddonfield_piano", "majestic_animations_props_12", "live_from_haddonfield_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_haddonfield_knife", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ItIsATrick",
				new AnimationData("majestic_animations_props_12", "troops_player", 0, looped: false, allowSprint: false, 500, "troops_trick", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_troops", "majestic_animations_props_12", "troops_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MiracleTrickshot",
				new AnimationData("majestic_animations_props_11", "miracle_trickshot", 0, looped: false, allowSprint: false, 500, "miracle_trickshot", new List<AnimationPropsData>
				{
					new AnimationPropsData("w_am_baseball", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("w_me_bat", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ReaperShowtime",
				new AnimationData("majestic_animations_props_11", "reaper_showtime", 1, looped: true, allowSprint: false, 500, "reaper_showtime", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_reaper_showtime", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Pickin",
				new AnimationData("majestic_animations_props_12", "pickin", 1, looped: true, allowSprint: false, 500, "pickin", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_banjo", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_chair_rot", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PilaTricycle",
				new AnimationData("majestic_animations_props_12", "billy_tricycle_player", 33, looped: true, allowSprint: false, 500, "billy_tricycle", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_billy_tricycle", "majestic_animations_props_12", "billy_tricycle_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PrisonerMugshotM",
				new AnimationData("majestic_animations_props_12", "prisoner_mugshot_player", 0, looped: false, allowSprint: false, 500, "prisoner_mugshot", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_prisoner_mugshot", "majestic_animations_props_12", "prisoner_mugshot_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_prisoner_table_male", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PrisonerMugshotF",
				new AnimationData("majestic_animations_props_12", "prisoner_mugshot_player", 0, looped: false, allowSprint: false, 500, "prisoner_mugshot", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_prisoner_mugshot", "majestic_animations_props_12", "prisoner_mugshot_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_prisoner_table_female", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SamuraiStrike",
				new AnimationData("majestic_animations_props_12", "samurai_strike", 0, looped: false, allowSprint: false, 500, "samurai_strike", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_samurai_katana", "majestic_animations_props_12", "samurai_strike_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KiotoFan",
				new AnimationData("majestic_animations_props_12", "kioto_fan", 33, looped: true, allowSprint: false, 500, "kioto_fan", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_kioto_fan", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RonaldGreeting",
				new AnimationData("majestic_animations_17", "ronald_greeting", 1, looped: true, allowSprint: false, 500, "ronald_greeting")
			},
			{
				"animations.list.PickMeUp",
				new AnimationData("majestic_animations_props_11", "pick_me_up_player", 33, looped: true, allowSprint: false, 0, "pick_me_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_pick_bear", "majestic_animations_props_11", "pick_me_up_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.IceMoves",
				new AnimationData("majestic_animations_props_10", "ice_moves_player", 0, looped: false, allowSprint: false, 0, "ice_moves", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ice_moves", "majestic_animations_props_10", "ice_moves_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Snowflakey",
				new AnimationData("majestic_animations_props_8", "snowflakey_player", 0, looped: false, allowSprint: false, 0, "snowflakey", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snowflakey", "majestic_animations_props_8", "snowflakey_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TeaTime",
				new AnimationData("majestic_animations_props_8", "tea_time", 33, looped: true, allowSprint: false, 0, "tea_time", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_tea_time_cup", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_tea_time_plate", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ChuggaChugga",
				new AnimationData("majestic_animations_props_13", "chugga_train_player", 33, looped: true, allowSprint: false, 0, "chugga_chugga_train", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_chugga_train", "majestic_animations_props_13", "chugga_train_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					}),
					new AnimationData("majestic_animations_props_13", "chugga_passenger_player", 33, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_chugga_passenger", "majestic_animations_props_13", "chugga_passenger_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.MoneyBlastin",
				new AnimationData("majestic_animations_props_13", "money_blastin_player", 0, looped: false, allowSprint: false, 0, "money_blastin", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_gun_money", "majestic_animations_props_13", "money_blastin_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Airboard",
				new AnimationData("majestic_animations_props_13", "snow_airboard", 33, looped: true, allowSprint: false, 0, "snow_airboard", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snow_airboard", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ToysFlip",
				new AnimationData("majestic_animations_props_13", "toys_flip_player", 49, looped: true, allowSprint: false, 0, "toys_flip", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_flip_toys", "majestic_animations_props_13", "toys_flip_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DeerCadabra",
				new AnimationData("majestic_animations_props_13", "deer_cadabra_player", 0, looped: false, allowSprint: false, 0, "deer_cadabra", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_deer_stick", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_deer_cadabra", "majestic_animations_props_13", "deer_cadabra_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_deer_particles", "majestic_animations_props_13", "deer_cadabra_particles", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CloudSwing",
				new AnimationData("majestic_animations_props_13", "cloud_swing_player", 1, looped: true, allowSprint: false, 500, "cloud_swing", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cloud_swing", "mj_cloud_swing_anim", "cloud_swing_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Boing",
				new AnimationData("majestic_animations_props_12", "boing_player", 33, looped: true, allowSprint: false, 0, "boing", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_boing", "majestic_animations_props_12", "boing_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ByeByeBye",
				new AnimationData("majestic_animations_17", "bye_bye_bye", 1, looped: true, allowSprint: false, 0, "bye_bye_bye", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_17", "bye_bye_bye", 1, looped: true)
				})
			},
			{
				"animations.list.Caffeinated",
				new AnimationData("majestic_animations_17", "caffeinated", 1, looped: true, allowSprint: false, 0, "caffeinated")
			},
			{
				"animations.list.Desirable",
				new AnimationData("majestic_animations_17", "desirable", 1, looped: true, allowSprint: false, 500, "desirable")
			},
			{
				"animations.list.WhatYouWant",
				new AnimationData("majestic_animations_17", "what_you_want", 1, looped: true, allowSprint: false, 0, "what_you_want")
			},
			{
				"animations.list.Entranced",
				new AnimationData("majestic_animations_15", "entranced", 1, looped: true, allowSprint: false, 0, "entranced")
			},
			{
				"animations.list.CompanyJig",
				new AnimationData("majestic_animations_15", "company_jig", 1, looped: true, allowSprint: false, 0, "company_jig")
			},
			{
				"animations.list.HeartbreakShuffle",
				new AnimationData("majestic_animations_15", "heartbreak_shuffle_1", 1, looped: true, allowSprint: false, 0, "heartbreak_shuffle", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_15", "heartbreak_shuffle_2", 1, looped: true)
				})
			},
			{
				"animations.list.PointAndStrut",
				new AnimationData("majestic_animations_15", "point_and_strut", 1, looped: true, allowSprint: false, 0, "point_and_strut")
			},
			{
				"animations.list.Breakneck",
				new AnimationData("majestic_animations_16", "breakneck", 1, looped: true, allowSprint: false, 0, "breakneck")
			},
			{
				"animations.list.NoTears",
				new AnimationData("majestic_animations_16", "no_tears", 1, looped: true, allowSprint: false, 0, "no_tears")
			},
			{
				"animations.list.LofiHeadbang",
				new AnimationData("majestic_animations_15", "lofi_headbang", 1, looped: true, allowSprint: false, 0, "lofi_headbang")
			},
			{
				"animations.list.BriteMoves",
				new AnimationData("majestic_animations_15", "brite_moves", 1, looped: true, allowSprint: false, 0, "brite_moves")
			},
			{
				"animations.list.WaddleAway",
				new AnimationData("majestic_animations_17", "waddle_away", 33, looped: true, allowSprint: false, 0, "waddle_away")
			},
			{
				"animations.list.GiftDrop",
				new AnimationData("majestic_animations_props_14", "gift_drop_player", 1, looped: true, allowSprint: false, 500, "gift_drop_christmas", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_gift_drop", "majestic_animations_props_14", "gift_drop_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SantaLaughing",
				new AnimationData("majestic_animations_props_14", "santa_xoxo_player", 1, looped: true, allowSprint: false, 500, "santa_hohoho", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_santa_xoxo", "majestic_animations_props_14", "santa_xoxo_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.XOXO",
				new AnimationData("majestic_animations_props_14", "xoxo_female_player", 0, looped: false, allowSprint: false, 500, "xoxo_female_kiss", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_xoxo_female", "majestic_animations_props_14", "xoxo_female_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DonkeyFlight",
				new AnimationData("majestic_animations_props_14", "shrek_donkey_player", 33, looped: true, allowSprint: false, 500, "shrek_donkey", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_shrek_donkey", "majestic_animations_props_14", "shrek_donkey_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.AlaskaPuffer",
				new AnimationData("majestic_animations_dances_2", "alaska_puffer", 1, looped: true, allowSprint: false, 0, "alaska_puffer")
			},
			{
				"animations.list.NyaArigato",
				new AnimationData("majestic_animations_props_15", "nya_arigato_player", 1, looped: true, allowSprint: false, 0, "nya_arigato", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_nya_arigato", "majestic_animations_props_15", "nya_arigato_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				}, new List<AnimationData>
				{
					new AnimationData("majestic_animations_props_15", "nya_arigato_player", 1, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
					{
						new AnimationPropsData("mj_nya_arigato", "majestic_animations_props_15", "nya_arigato_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
					})
				})
			},
			{
				"animations.list.Shine",
				new AnimationData("majestic_animations_dances_3", "shine", 1, looped: true, allowSprint: false, 500, "shine_majestic")
			},
			{
				"animations.list.ExumShuffle",
				new AnimationData("majestic_animations_dances_3", "exum_shuffle", 1, looped: true, allowSprint: false, 0, "exum_shuffle")
			},
			{
				"animations.list.LemonMelonCoockie",
				new AnimationData("majestic_animations_dances_3", "lemon_melon_coockie", 1, looped: true, allowSprint: false, 0, "lemon_coockie")
			},
			{
				"animations.list.SweetBumbleBee",
				new AnimationData("majestic_animations_dances_3", "sweet_bumble_bee", 1, looped: true, allowSprint: false, 0, "sweet_bumble_bee")
			},
			{
				"animations.list.SurfinBird",
				new AnimationData("majestic_animations_15", "surfin_bird", 1, looped: true, allowSprint: false, 0, "surfin_bird")
			},
			{
				"animations.list.DeepExplorer",
				new AnimationData("majestic_animations_17", "deep_explorer", 1, looped: true, allowSprint: false, 0, "deep_explorer")
			},
			{
				"animations.list.LucidDreams",
				new AnimationData("majestic_animations_17", "lucid_dreams", 1, looped: true, allowSprint: false, 0, "lucid_dreams")
			},
			{
				"animations.list.Smitten",
				new AnimationData("majestic_animations_17", "smitted", 1, looped: true, allowSprint: false, 0, "smitten")
			},
			{
				"animations.list.Commited",
				new AnimationData("majestic_animations_17", "commited_player_one", 1, looped: true, allowSprint: false, 0, "committed", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_17", "commited_player_two", 1, looped: true)
				})
			},
			{
				"animations.list.RibbonDancer",
				new AnimationData("majestic_animations_props_8", "ribbon_dance_player", 1, looped: true, allowSprint: false, 0, "ribbon_dance", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ribbon_dance", "majestic_animations_props_8", "ribbon_dance_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.AmazingCube",
				new AnimationData("majestic_animations_props_15", "amazing_cube_player", 49, looped: true, allowSprint: false, 0, "amazing_cube", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_amazing_cube", "majestic_animations_props_15", "amazing_cube_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ASMRKeys",
				new AnimationData("majestic_animations_props_15", "asmr_keys", 1, looped: true, allowSprint: false, 0, "asmr_keys", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_keyboard_rgb", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CupidArrow",
				new AnimationData("majestic_animations_props_15", "cupid_arrow_player", 1, looped: true, allowSprint: false, 0, "cupid_arrow", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cupid_arrow", "majestic_animations_props_15", "cupid_arrow_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MikuLive",
				new AnimationData("majestic_animations_props_15", "miku_live_player", 1, looped: true, allowSprint: false, 0, "miku_live", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_miku_live", "majestic_animations_props_15", "miku_live_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Accolades",
				new AnimationData("majestic_animations_props_15", "accolades_player", 1, looped: true, allowSprint: false, 0, "accolades", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_accolades", "majestic_animations_props_15", "accolades_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DillWithIt",
				new AnimationData("majestic_animations_props_16", "dill_with_it_player", 0, looped: false, allowSprint: false, 500, "dill_with_it", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_dill_with_it", "majestic_animations_props_16", "dill_with_it_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Popcorn",
				new AnimationData("majestic_animations_props_16", "popcorn_player", 49, looped: true, allowSprint: false, 500, "popcorn", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_popcorn", "majestic_animations_props_16", "popcorn_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Surrender",
				new AnimationData("majestic_animations_props_16", "surrender_player", 48, looped: false, allowSprint: false, 500, "surrender", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_surrender_flag", "majestic_animations_props_16", "surrender_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.JumpRopeJig",
				new AnimationData("majestic_animations_props_10", "jump_rope_jig_player", 1, looped: true, allowSprint: false, 500, "jump_rope_jig", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_jump_rope_jig", "majestic_animations_props_10", "jump_rope_jig_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TickTock",
				new AnimationData("majestic_animations_props_16", "tick_tock_player", 0, looped: false, allowSprint: false, 500, "tick_tock", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_tick_tock", "majestic_animations_props_16", "tick_tock_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ShareTheWealth",
				new AnimationData("majestic_animations_props_16", "wcash_player", 1, looped: true, allowSprint: false, 500, "share_the_wealth", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cash_wealth", "majestic_animations_props_16", "wcash_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CoinRain",
				new AnimationData("majestic_animations_props_16", "money_rain_player", 1, looped: true, allowSprint: false, 500, "coin_rain", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_coin_rain", "majestic_animations_props_16", "money_rain_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Ballsy",
				new AnimationData("majestic_animations_props_10", "ballsy_player", 1, looped: true, allowSprint: false, 500, "ballsy", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ballsy", "majestic_animations_props_10", "ballsy_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LightWeight",
				new AnimationData("majestic_animations_props_16", "light_weight", 1, looped: true, allowSprint: false, 500, "light_weight", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_barbell_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_barbell_01", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Target",
				new AnimationData("majestic_animations_props_16", "target_player", 49, looped: true, allowSprint: false, 500, "target", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_target_arrow", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_target_tee", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TornadoSpin",
				new AnimationData("majestic_animations_props_8", "tornado_spin_player", 1, looped: true, allowSprint: false, 500, "tornado_spin", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_tornado_spin", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KickUps",
				new AnimationData("majestic_animations_props_10", "kick_ups_player", 1, looped: true, allowSprint: false, 500, "kick_up", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ld_soc_ball_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CleansingFlame",
				new AnimationData("majestic_animations_props_16", "cleansing_flame", 1, looped: true, allowSprint: false, 500, "cleansing_flame", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cleansing_flame", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CloseToYou",
				new AnimationData("majestic_animations_18", "close_to_you_1_player", 1, looped: true, allowSprint: false, 500, "close_to_you", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_18", "close_to_you_2_player", 1, looped: true)
				})
			},
			{
				"animations.list.Attraction",
				new AnimationData("majestic_animations_18", "attraction", 1, looped: true, allowSprint: false, 500, "attraction")
			},
			{
				"animations.list.CaliforniaLove",
				new AnimationData("majestic_animations_18", "california_love", 1, looped: true, allowSprint: false, 500, "california_love")
			},
			{
				"animations.list.Dimensional",
				new AnimationData("majestic_animations_18", "dimensional", 1, looped: true, allowSprint: false, 500, "dimensional")
			},
			{
				"animations.list.KeepMeSatisfied",
				new AnimationData("majestic_animations_18", "keep_me_satisfied", 1, looped: true, allowSprint: false, 500, "keep_me_satishfied")
			},
			{
				"animations.list.Click",
				new AnimationData("majestic_animations_18", "click", 0, looped: false, allowSprint: false, 500, "click")
			},
			{
				"animations.list.LovelySigns",
				new AnimationData("majestic_animations_dances_4", "lovely_signs", 0, looped: false, allowSprint: false, 500)
			},
			{
				"animations.list.Pokedance",
				new AnimationData("majestic_animations_dances_4", "pokemon_dance", 1, looped: true, allowSprint: false, 500, "pokemon_dance")
			},
			{
				"animations.list.Doodle",
				new AnimationData("majestic_animations_dances_5", "doodle", 1, looped: true, allowSprint: false, 500, "doodle")
			},
			{
				"animations.list.CrankItUp",
				new AnimationData("majestic_animations_dances_4", "crank_it_up", 1, looped: true, allowSprint: false, 500, "crank_it_up", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_dances_4", "crank_it_up", 1, looped: true),
					new AnimationData("majestic_animations_dances_4", "crank_it_up", 1, looped: true),
					new AnimationData("majestic_animations_dances_4", "crank_it_up", 1, looped: true)
				})
			},
			{
				"animations.list.Anxiety",
				new AnimationData("majestic_animations_dances_4", "anxiety", 1, looped: true, allowSprint: false, 500, "anxiety")
			},
			{
				"animations.list.APT",
				new AnimationData("majestic_animations_dances_4", "apt", 1, looped: true, allowSprint: false, 500, "apt")
			},
			{
				"animations.list.WaitChallenge",
				new AnimationData("majestic_animations_dances_5", "wait_challenge", 1, looped: true, allowSprint: false, 500, "wait_challenge")
			},
			{
				"animations.list.PassoBemSolto",
				new AnimationData("majestic_animations_dances_5", "el_paso_beam", 1, looped: true, allowSprint: false, 500, "passo_bem_solto")
			},
			{
				"animations.list.LezginkaSuper",
				new AnimationData("majestic_animations_dances_5", "lezginka_custom", 1, looped: true, allowSprint: false, 500, "lezginka")
			},
			{
				"animations.list.Lambada",
				new AnimationData("majestic_animations_dances_6", "lambada", 1, looped: true, allowSprint: false, 0, "lambada")
			},
			{
				"animations.list.DieWithASmile",
				new AnimationData("majestic_animations_props_17", "smile_guitar", 1, looped: true, allowSprint: false, 0, "die_with_a_smile", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_smile_guitar", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MagicCards",
				new AnimationData("majestic_animations_props_17", "magic_cards_player", 0, looped: false, allowSprint: false, 0, "magic_cards", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_magic_cards", "majestic_animations_props_17", "magic_cards_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ServeStance",
				new AnimationData("majestic_animations_props_17", "serve_stance", 1, looped: true, allowSprint: false, 0, "serve_stance", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_tennis_rack_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_tennis_ball", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PaddleRoyale",
				new AnimationData("majestic_animations_props_17", "paddle_royale_player", 49, looped: true, allowSprint: false, 0, "paddle_royale", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_paddle_royale", "majestic_animations_props_17", "paddle_royale_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.AFK",
				new AnimationData("majestic_animations_props_8", "afk_player", 49, looped: true, allowSprint: false, 0, "afk", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_afk_plate", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Super",
				new AnimationData("majestic_animations_props_10", "sign_right_hand", 49, looped: true, allowSprint: false, 0, "sign_right_hand", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_congestion", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.NewsVan",
				new AnimationData("majestic_animations_props_17", "news_van_player", 33, looped: true, allowSprint: false, 0, "newsvan", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_newsvan", "majestic_animations_props_17", "news_van_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_v_cam_01", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.DronePapped",
				new AnimationData("majestic_animations_props_17", "drone_papped_player", 0, looped: false, allowSprint: false, 0, "drone_papped", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_drone_papped", "majestic_animations_props_17", "drone_papped_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SideStep",
				new AnimationData("majestic_animations_19", "side_step", 1, looped: true, allowSprint: false, 0, "side_step")
			},
			{
				"animations.list.CheChe",
				new AnimationData("majestic_animations_19", "che_che", 1, looped: true, allowSprint: false, 0, "che_che")
			},
			{
				"animations.list.SwagSurfin",
				new AnimationData("majestic_animations_19", "swag_surfin", 1, looped: true, allowSprint: false, 0, "swag_surfin")
			},
			{
				"animations.list.Disco",
				new AnimationData("majestic_animations_19", "disco_player_one", 1, looped: true, allowSprint: false, 0, "disco_surf", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_19", "disco_player_two", 1, looped: true)
				})
			},
			{
				"animations.list.ConfessYourLove",
				new AnimationData("majestic_animations_dances_8", "confess_your_love", 1, looped: true, allowSprint: false, 0, "confess_you_love")
			},
			{
				"animations.list.DiaDelica",
				new AnimationData("majestic_animations_dances_8", "dia_delica", 1, looped: true, allowSprint: false, 0, "dia_delica")
			},
			{
				"animations.list.KillinItGirl",
				new AnimationData("majestic_animations_dances_8", "killin_it_girl", 1, looped: true, allowSprint: false, 0, "killin_it_girl")
			},
			{
				"animations.list.Limits",
				new AnimationData("majestic_animations_dances_8", "limits", 1, looped: true, allowSprint: false, 0, "limits")
			},
			{
				"animations.list.Mutt",
				new AnimationData("majestic_animations_dances_8", "mutt_dance", 1, looped: true, allowSprint: false, 0, "muttt_dance")
			},
			{
				"animations.list.RockYourBody",
				new AnimationData("majestic_animations_dances_6", "rock_your_body", 1, looped: true, allowSprint: false, 0, "rock_you_body")
			},
			{
				"animations.list.AuraFarming",
				new AnimationData("majestic_animations_dances_6", "boat_aura_farming", 1, looped: true, allowSprint: false, 0, "aura_farming")
			},
			{
				"animations.list.Marabu",
				new AnimationData("majestic_animations_dances_6", "marabu", 1, looped: true, allowSprint: false, 0, "aist_marabu")
			},
			{
				"animations.list.LezginkaTwirl",
				new AnimationData("majestic_animations_dances_6", "lezginka_twirl", 1, looped: true, allowSprint: false, 0, "lezginka_twirl")
			},
			{
				"animations.list.OctopusBackflip",
				new AnimationData("majestic_animations_dances_7", "octopus_kickflip", 0, looped: false, allowSprint: false, 0, "octopus_backflip")
			},
			{
				"animations.list.OctopusStand",
				new AnimationData("majestic_animations_dances_7", "octopus_stand", 1, looped: true)
			},
			{
				"animations.list.BullyMaguire",
				new AnimationData("majestic_animations_dances_7", "evil_dance", 1, looped: true, allowSprint: false, 0, "evil_dance")
			},
			{
				"animations.list.SUI",
				new AnimationData("majestic_animations_dances_7", "sui", 0, looped: false, allowSprint: false, 0, "suiii")
			},
			{
				"animations.list.Scarewow",
				new AnimationData("majestic_animations_props_18", "scarewow_player", 1, looped: true, allowSprint: false, 500, "scarewow", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_scarewow", "majestic_animations_props_18", "scarewow_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GhostRider",
				new AnimationData("majestic_animations_props_18", "ghost_rider_player", 33, looped: true, allowSprint: false, 500, "ghost_riderr", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ghost", "majestic_animations_props_18", "ghost_rider_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilUfo",
				new AnimationData("majestic_animations_props_18", "lil_saucer_player", 33, looped: true, allowSprint: false, 500, "lil_saucer", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_lil_saucer", "majestic_animations_props_18", "lil_saucer_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Chainsaw",
				new AnimationData("majestic_animations_props_18", "chainsaw", 1, looped: true, allowSprint: false, 500, "chainsaw", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_chainsaw_anim", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BooBox",
				new AnimationData("majestic_animations_props_18", "boo_box", 33, looped: true, allowSprint: false, 500, "boo_box", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_boo_box", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KnifeInspect",
				new AnimationData("majestic_animations_props_18", "knife_inspect", 33, looped: true, allowSprint: false, 500, "knife_inspect", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_knife", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TerrifierBox",
				new AnimationData("majestic_animations_props_18", "clown_box_player", 49, looped: true, allowSprint: false, 500, "clown_box", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_clown_box", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Mwahaha",
				new AnimationData("majestic_animations_19", "mwahaha", 1, looped: true, allowSprint: false, 500, "mwahaha")
			},
			{
				"animations.list.SquidGame",
				new AnimationData("majestic_animations_19", "squid_game", 1, looped: true, allowSprint: false, 500, "squid_game")
			},
			{
				"animations.list.Wednesday",
				new AnimationData("majestic_animations_19", "wednesday_dance", 1, looped: true, allowSprint: false, 500, "wednesday")
			},
			{
				"animations.list.SugarTongue",
				new AnimationData("majestic_animations_dances_7", "sugar_tongue", 1, looped: true, allowSprint: false, 500, "sugar_tongue")
			},
			{
				"animations.list.SurvivorNurse",
				new AnimationData("majestic_animations_props_custom_2", "nurse", 1, looped: true, allowSprint: false, 0, "nurse", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_nurse_pipe", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CoffeeHand",
				new AnimationData("majestic_animations_props_19", "coffe_cup", 49, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ing_coffeecup_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ThePiper",
				new AnimationData("majestic_animations_props_20", "the_piper", 1, looped: true, allowSprint: false, 0, "piper", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_sax_pipe", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FrozenHorse",
				new AnimationData("majestic_animations_props_19", "frozen_horse", 1, looped: true, allowSprint: false, 0, "frozen_horse", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_frozen_horse", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SantaSnowglobe",
				new AnimationData("majestic_animations_props_20", "christmas_snowglobe", 1, looped: true, allowSprint: false, 0, "santa_snowglobe", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_christmas_snowglobe", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.NiceLust",
				new AnimationData("majestic_animations_props_19", "nice_lust_player", 0, looped: false, allowSprint: false, 0, "nice_lust", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_nice_lust", "majestic_animations_props_19", "nice_lust_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SnowBunny",
				new AnimationData("majestic_animations_props_14", "snow_bunny_player", 1, looped: true, allowSprint: false, 0, "snow_gift_bunny", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snow_bunny", "majestic_animations_props_14", "snow_bunny_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LootFlex",
				new AnimationData("majestic_animations_props_19", "loot_flex_player", 49, looped: true, allowSprint: false, 0, "loot_flex", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_loot_flex", "majestic_animations_props_19", "loot_flex_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BowGo",
				new AnimationData("majestic_animations_props_20", "bow_go", 33, looped: true, allowSprint: false, 0, "bow_go", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_bow_go", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_el_guitar_01", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FireworkRider",
				new AnimationData("majestic_animations_props_19", "firework_flying", 33, looped: true, allowSprint: false, 0, "firework_rider", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_firework_flying", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Snowracer",
				new AnimationData("majestic_animations_props_20", "snowracer_player", 33, looped: true, allowSprint: false, 0, "snegokat", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_snowracer", "majestic_animations_props_20", "snowracer_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SparklerDrums",
				new AnimationData("majestic_animations_props_20", "sparker_drums", 1, looped: true, allowSprint: false, 0, "sparkler_bells", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_christmas_sparker", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_christmas_sparker", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.EmojiLove",
				new AnimationData("majestic_animations_props_19", "3d_emoji_love", 49, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_3d_emoji", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.EmojiClown",
				new AnimationData("majestic_animations_props_19", "emoji_hand_clown", 49, looped: true, allowSprint: false, 0, "clown_2d_emoji", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_emoji_clown", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Cliche",
				new AnimationData("majestic_animations_20", "cliche", 1, looped: true, allowSprint: false, 0, "cliche")
			},
			{
				"animations.list.Song2",
				new AnimationData("majestic_animations_20", "song_2", 1, looped: true, allowSprint: false, 0, "song_2")
			},
			{
				"animations.list.Two",
				new AnimationData("majestic_animations_20", "two", 1, looped: true, allowSprint: false, 0, "two")
			},
			{
				"animations.list.GetLucky",
				new AnimationData("majestic_animations_20", "get_lucky", 1, looped: true, allowSprint: false, 0, "get_lucky")
			},
			{
				"animations.list.DreamStance",
				new AnimationData("majestic_animations_20", "dream_stance", 1, looped: true, allowSprint: false, 0, "dream_stance")
			},
			{
				"animations.list.Mystical",
				new AnimationData("majestic_animations_20", "mystical_magical", 1, looped: true, allowSprint: false, 0, "mystical_magic")
			},
			{
				"animations.list.LoveGame",
				new AnimationData("majestic_animations_dances_9", "love_game", 1, looped: true, allowSprint: false, 0, "love_game")
			},
			{
				"animations.list.NewJeans",
				new AnimationData("majestic_animations_dances_9", "new_jeans", 1, looped: true, allowSprint: false, 0, "new_jeans")
			},
			{
				"animations.list.CountryBells",
				new AnimationData("majestic_animations_dances_9", "country_bells", 1, looped: true, allowSprint: false, 0, "country_bells")
			},
			{
				"animations.list.TurnUp",
				new AnimationData("majestic_animations_dances_9", "rakai", 1, looped: true, allowSprint: false, 0, "rakai_turn_up")
			},
			{
				"animations.list.Pocoyo",
				new AnimationData("majestic_animations_dances_9", "pocoyo", 1, looped: true, allowSprint: false, 0, "pocoyo")
			},
			{
				"animations.list.DarkDiscount",
				new AnimationData("majestic_animations_dances_9", "overdose", 1, looped: true, allowSprint: false, 0, "prince_overdose")
			},
			{
				"animations.list.DeerSleigh",
				new AnimationData("majestic_animations_props_20", "deer_sleigh_player", 33, looped: true, allowSprint: false, 0, "deer_sleigh", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_deer_sleigh", "majestic_animations_props_20", "deer_sleigh_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GorillaDance",
				new AnimationData("majestic_animations_dances_10", "gorilla", 1, looped: true, allowSprint: false, 500, "gorilla_dance")
			},
			{
				"animations.list.WithLove",
				new AnimationData("majestic_animations_props_21", "so_heart_player", 0, looped: false, allowSprint: false, 0, "with_love", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_so_heart", "majestic_animations_props_21", "so_heart_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FeelIt",
				new AnimationData("majestic_animations_20", "feel_it_1p", 1, looped: true, allowSprint: false, 0, "feel_it", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_20", "feel_it_2p", 1, looped: true)
				})
			},
			{
				"animations.list.Miau",
				new AnimationData("majestic_animations_props_custom_3", "miau", 1, looped: true, allowSprint: false, 0, "miau", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_miau_heart", "majestic_animations_props_custom_3", "miau_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_miau_eye", "", "", 31086, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.EvilUmbrella",
				new AnimationData("majestic_animations_props_21", "evil_umbrella_player", 1, looped: true, allowSprint: false, 500, "evil_umbrella", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_evil_umbrella_cash", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_evil_umbrella", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.LilCircuitRacer",
				new AnimationData("majestic_animations_props_21", "circuit_racer_player", 33, looped: true, allowSprint: false, 500, "circuit_racer", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_circuit_racer", "majestic_animations_props_21", "circuit_racer_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BallControl",
				new AnimationData("majestic_animations_props_21", "ball_control_player", 0, looped: false, allowSprint: false, 500, "ball_control", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ball_control", "majestic_animations_props_21", "ball_control_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Cardboard",
				new AnimationData("majestic_animations_props_21", "cardboard", 49, looped: true, allowSprint: false, 500, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cardboard", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.RamenBreak",
				new AnimationData("majestic_animations_props_21", "ramen_break", 1, looped: true, allowSprint: false, 500, "ramen_break", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ramen_break_stick", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_ramen_break_stick_soup", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("v_res_tre_stool_leather", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Spinner",
				new AnimationData("majestic_animations_props_21", "spinner", 49, looped: true, allowSprint: false, 500, "spinner_finger", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_spinner_figget", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TogasGlee",
				new AnimationData("majestic_animations_props_21", "togas_glee_player", 0, looped: false, allowSprint: false, 500, "togas_glee", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_togas_glee", "majestic_animations_props_21", "togas_glee_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_knife", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FanFervor",
				new AnimationData("majestic_animations_props_22", "fan_fervor_player", 49, looped: true, allowSprint: false, 500, "fan_fervor", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_fan_fervor", "majestic_animations_props_22", "fan_fervor_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Poranoid",
				new AnimationData("majestic_animations_props_22", "ascend", 1, looped: true, allowSprint: false, 500, "paranoid", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_el_guitar_03", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.WishingStar",
				new AnimationData("majestic_animations_props_22", "wishing_star_player", 0, looped: false, allowSprint: false, 500, "wishing_star", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_wishing_star", "majestic_animations_props_22", "wishing_star_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Go",
				new AnimationData("majestic_animations_21", "go", 1, looped: true, allowSprint: false, 500, "go_dance")
			},
			{
				"animations.list.DestroyMe",
				new AnimationData("majestic_animations_21", "destroy_me", 1, looped: true, allowSprint: false, 500, "destroy_me")
			},
			{
				"animations.list.RatherLie",
				new AnimationData("majestic_animations_21", "rather_lie", 1, looped: true, allowSprint: false, 500, "rather_lie")
			},
			{
				"animations.list.ThoughtIWasDead",
				new AnimationData("majestic_animations_21", "thought_i_was_dead", 1, looped: true, allowSprint: false, 500, "thought_i_was_dead")
			},
			{
				"animations.list.Jump",
				new AnimationData("majestic_animations_21", "jump", 1, looped: true, allowSprint: false, 500, "jump_jump")
			},
			{
				"animations.list.YouNeverCanTell",
				new AnimationData("majestic_animations_21", "never_can_tell_1", 1, looped: true, allowSprint: false, 500, "never_can_tell", null, new List<AnimationData>
				{
					new AnimationData("majestic_animations_21", "never_can_tell_2", 1, looped: true)
				})
			},
			{
				"animations.list.JuFufu",
				new AnimationData("majestic_animations_20", "jufufu", 1, looped: true, allowSprint: false, 500, "jufufu")
			},
			{
				"animations.list.ComeNGo",
				new AnimationData("majestic_animations_21", "come_n_go", 1, looped: true, allowSprint: false, 500, "come_n_go")
			},
			{
				"animations.list.SummoningJutsu",
				new AnimationData("majestic_animations_21", "summoning_jutsu", 33, looped: true, allowSprint: false, 500)
			},
			{
				"animations.list.SixSeven",
				new AnimationData("majestic_animations_props_23", "six_seven", 49, looped: true, allowSprint: false, 500, "six_seven", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_six_seven", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.TheSpark",
				new AnimationData("majestic_animations_22", "the_spark", 1, looped: true, allowSprint: false, 500, "the_spark")
			},
			{
				"animations.list.PacBrained",
				new AnimationData("majestic_animations_props_22", "pacman_player", 1, looped: true, allowSprint: false, 0, "pacman_brained", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_pacman", "majestic_animations_props_22", "pacman_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("v_res_tre_stool_leather", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ChampionCelebration",
				new AnimationData("majestic_animations_props_22", "champion_celebration", 1, looped: true, allowSprint: false, 0, "champion_celebration", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_trophy_cup", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PunchingPractice",
				new AnimationData("majestic_animations_20", "punching_practice", 1, looped: true, allowSprint: false, 0, "punching_practice")
			},
			{
				"animations.list.WhatYouSaying",
				new AnimationData("majestic_animations_dances_10", "what_you_saying", 1, looped: true, allowSprint: false, 0, "what_you_saying")
			},
			{
				"animations.list.Nobody",
				new AnimationData("majestic_animations_dances_10", "nobody", 1, looped: true, allowSprint: false, 500, "nobody")
			},
			{
				"animations.list.Pioneer",
				new AnimationData("majestic_animations_props_custom_3", "pioneer", 1, looped: true, allowSprint: false, 500, "pioneer", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_pioner_bulge", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.NoBaditao",
				new AnimationData("majestic_animations_dances_10", "no_baditao", 1, looped: true, allowSprint: false, 500, "no_baditao")
			},
			{
				"animations.list.Slicing",
				new AnimationData("majestic_animations_props_custom_3", "kitchen_anim_1", 49, looped: true, allowSprint: false, 500, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_kitchen_knife", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_kitchen_board", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Gentleman",
				new AnimationData("majestic_animations_props_23", "high_kicks", 1, looped: true, allowSprint: false, 0, "gentleman", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_cs_walking_stick", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("reh_prop_reh_hat_cowboy_01a", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.PhoneReaction",
				new AnimationData("majestic_animations_props_23", "phone_reaction_player", 49, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_phone_reaction", "majestic_animations_props_23", "phone_reaction_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_phone_reaction_mobile", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Balloons",
				new AnimationData("majestic_animations_props_23", "balloon_player", 49, looped: true, allowSprint: false, 0, "ballons", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ballons", "majestic_animations_props_23", "balloon_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FootballTraining",
				new AnimationData("majestic_animations_props_23", "fancy_footwork", 1, looped: true, allowSprint: false, 0, "footwork", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ld_soc_ball_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.JumpRope",
				new AnimationData("majestic_animations_props_23", "skipper_player", 1, looped: true, allowSprint: false, 0, "jumprope_2", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_skipper", "majestic_animations_props_23", "skipper_prop", 6286, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Judge",
				new AnimationData("majestic_animations_props_23", "gavel", 1, looped: true, allowSprint: false, 0, "gavel_stand", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_gavel_stand", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_gavel_stick", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BasketballTraining",
				new AnimationData("majestic_animations_props_23", "basketball_tricks", 1, looped: true, allowSprint: false, 0, "basketball_train", new List<AnimationPropsData>
				{
					new AnimationPropsData("prop_bskball_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Baseball",
				new AnimationData("majestic_animations_props_23", "doggy_ball_player", 1, looped: true, allowSprint: false, 0, "baseball", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_doggy_ball", "majestic_animations_props_23", "doggy_ball_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("w_me_bat", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GanDaGana",
				new AnimationData("majestic_animations_dances_11", "gandagana", 1, looped: true, allowSprint: false, 0, "gandagana")
			},
			{
				"animations.list.Fiery",
				new AnimationData("majestic_animations_props_23", "fire_spinner_player", 1, looped: true, allowSprint: false, 0, "fire_spinner", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_fire_spinner", "majestic_animations_props_23", "fire_spinner_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Crescent",
				new AnimationData("majestic_animations_props_24", "crescent", 1, looped: true, allowSprint: false, 0, "crescent", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_half_crescent", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_half_book_c", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("prop_pencil_01", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Raven",
				new AnimationData("majestic_animations_props_24", "raven_player", 0, looped: false, allowSprint: false, 0, "raven", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_raven", "majestic_animations_props_24", "raven_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ComeOn",
				new AnimationData("majestic_animations_22", "come_baby", 1, looped: true, allowSprint: false, 0, "come_baby")
			},
			{
				"animations.list.HandsOnMyBody",
				new AnimationData("majestic_animations_22", "im_sorry", 1, looped: true, allowSprint: false, 0, "im_sorry")
			},
			{
				"animations.list.GotOptions",
				new AnimationData("majestic_animations_22", "options", 1, looped: true, allowSprint: false, 0, "options")
			},
			{
				"animations.list.BackToBack",
				new AnimationData("majestic_animations_22", "buzzin", 1, looped: true, allowSprint: false, 0, "buzzin")
			},
			{
				"animations.list.SaoPaulo",
				new AnimationData("majestic_animations_22", "sau_paulo", 1, looped: true, allowSprint: false, 0, "paulo")
			},
			{
				"animations.list.Circle",
				new AnimationData("majestic_animations_22", "take_me_thru", 1, looped: true, allowSprint: false, 0, "take_me_thru")
			},
			{
				"animations.list.Space",
				new AnimationData("majestic_animations_22", "atmosphere", 1, looped: true, allowSprint: false, 0, "atmosphere")
			},
			{
				"animations.list.9TTang",
				new AnimationData("majestic_animations_dances_11", "tang", 1, looped: true, allowSprint: false, 0, "tang")
			},
			{
				"animations.list.GangGang",
				new AnimationData("majestic_animations_dances_11", "gang_gang", 1, looped: true, allowSprint: false, 0, "ganggang")
			},
			{
				"animations.list.BOOchallenge",
				new AnimationData("majestic_animations_dances_11", "boo_challenge", 1, looped: true, allowSprint: false, 0, "boo_challenge")
			},
			{
				"animations.list.StankyLeg",
				new AnimationData("majestic_animations_dances_11", "stanky_leg", 1, looped: true, allowSprint: false, 0, "stanky_leg")
			},
			{
				"animations.list.TakaLaDentro",
				new AnimationData("majestic_animations_dances_11", "taka_la_dentro", 1, looped: true, allowSprint: false, 0, "taka_del_taro")
			},
			{
				"animations.list.Acrobatics",
				new AnimationData("majestic_animations_22", "acrobatics", 1048576, looped: false, allowSprint: false, 0, "acrobatics")
			},
			{
				"animations.list.SniperTechnique",
				new AnimationData("majestic_animations_props_24", "heavy_inspect", 49, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_hvy_sniper", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CowboyMaster",
				new AnimationData("majestic_animations_props_24", "revolver_spin", 1048609, looped: true, allowSprint: false, 0, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("w_pi_revolver_b", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("w_pi_revolver_b", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GingersCat",
				new AnimationData("majestic_animations_props_24", "ginger_cat_player", 1, looped: true, allowSprint: false, 0, "ginger_kitty", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_ginger_cat", "majestic_animations_props_24", "ginger_cat_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SoccerJuggling",
				new AnimationData("majestic_animations_props_custom_4", "soccer_juggling", 1, looped: true, allowSprint: false, 500, "soccer_juggling", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ld_soc_ball_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MCLSkullGold",
				new AnimationData("majestic_animations_props_25", "mcl_place_skull_gold", 1, looped: true, allowSprint: false, 500, "champion", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mcl_skull_gold", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_mcl_skull_confetti", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MCLSkullSilver",
				new AnimationData("majestic_animations_props_25", "mcl_place_skull_gold", 1, looped: true, allowSprint: false, 500, "champion", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mcl_skull_silver", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_mcl_skull_confetti", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MCLSkullBronze",
				new AnimationData("majestic_animations_props_25", "mcl_place_skull_gold", 1, looped: true, allowSprint: false, 500, "champion", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mcl_skull_med", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_mcl_skull_confetti", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.GrenadeJuggling",
				new AnimationData("majestic_animations_props_25", "grenades", 1, looped: true, allowSprint: false, 0, "mcl_grenade_juggling", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_grenade_molotov", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_grenade_smoke", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.FakePistol",
				new AnimationData("majestic_animations_props_25", "revolver_flag_player", 0, looped: false, allowSprint: false, 0, "gz_fake_pistol", new List<AnimationPropsData>
				{
					new AnimationPropsData("w_pi_revolver_g", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_revolver_flag", "majestic_animations_props_25", "revolver_flag_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.VictoryFlag",
				new AnimationData("majestic_animations_props_25", "gunzone_flag", 1, looped: true, allowSprint: false, 0, "gunzone_flag", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_gunzone_flag", "majestic_animations_props_25", "gunzone_flag_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MCLMap",
				new AnimationData("majestic_animations_props_25", "mcl_map", 48, looped: false, allowSprint: false, 0, "check_the_map", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mcl_map", "majestic_animations_props_25", "mcl_map_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Reloading",
				new AnimationData("majestic_animations_props_25", "mag_reload", 49, looped: true, allowSprint: false, 0, "mag_reload", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_reload_bullet", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("w_ar_bullpupriflemk2_mag2", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MCLKing",
				new AnimationData("majestic_animations_props_25", "mcl_king", 0, looped: false, allowSprint: false, 0, "mcl_king", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_mcl_king", "majestic_animations_props_25", "mcl_king_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.KnifeFlipping",
				new AnimationData("majestic_animations_props_26", "knife_tricks", 49, looped: true, allowSprint: false, 500, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("w_me_knife_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ChairCoffee",
				new AnimationData("majestic_animations_props_26", "chair_coffe", 1, looped: true, allowSprint: false, 500, "", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ing_coffeecup_01", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("hei_prop_hei_skid_chair", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Bullseye",
				new AnimationData("majestic_animations_23", "on_target", 0, looped: false, allowSprint: false, 500, "bullseye")
			},
			{
				"animations.list.LookForYou",
				new AnimationData("majestic_animations_23", "12_to_12", 1, looped: true, allowSprint: false, 0, "look_for_you")
			},
			{
				"animations.list.Temperature",
				new AnimationData("majestic_animations_23", "down", 1, looped: true, allowSprint: false, 0, "temperature")
			},
			{
				"animations.list.GetInThere",
				new AnimationData("majestic_animations_23", "im_so_atl", 1, looped: true, allowSprint: false, 0, "get_in_there")
			},
			{
				"animations.list.GoGoGo",
				new AnimationData("majestic_animations_23", "luxe_step", 1, looped: true, allowSprint: false, 0, "go_go_go")
			},
			{
				"animations.list.ScubaBoo",
				new AnimationData("majestic_animations_23", "scuba_juke", 1, looped: true, allowSprint: false, 0, "scuba_boo")
			},
			{
				"animations.list.Funny",
				new AnimationData("majestic_animations_23", "sweet_step", 1, looped: true, allowSprint: false, 0, "funny")
			},
			{
				"animations.list.NoPape",
				new AnimationData("majestic_animations_23", "ta_ok", 1, looped: true, allowSprint: false, 0, "no_pape")
			},
			{
				"animations.list.SheGoes",
				new AnimationData("majestic_animations_23", "there_she_goes", 1, looped: true, allowSprint: false, 0, "she_goes")
			},
			{
				"animations.list.RGBCircle",
				new AnimationData("majestic_animations_props_26", "summer", 1, looped: true, allowSprint: false, 0, "rgb_circle", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_summer_rgb", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Raws",
				new AnimationData("majestic_animations_props_26", "stepper", 1, looped: true, allowSprint: false, 0, "raws", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_grenade_smoke", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_grenade_smoke", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BallStand",
				new AnimationData("majestic_animations_props_26", "rolly_ball", 1, looped: true, allowSprint: false, 0, "ball_stand", new List<AnimationPropsData>
				{
					new AnimationPropsData("p_ld_soc_ball_01", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CarpetRide",
				new AnimationData("majestic_animations_props_26", "carpet_ride_player", 33, looped: true, allowSprint: false, 0, "lil_carpet", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_carpet_ride", "majestic_animations_props_26", "carpet_ride_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Bubbles",
				new AnimationData("majestic_animations_props_26", "bubbles", 1, looped: true, allowSprint: false, 0, "bubbles", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_bubbles_particles", "majestic_animations_props_26", "bubbles_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_bubbles_stick", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_bubbles_bottle", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MJCoinFlip",
				new AnimationData("majestic_animations_props_26", "coin_toss", 33, looped: true, allowSprint: false, 0, "mcoin_flipped", new List<AnimationPropsData>
				{
					new AnimationPropsData("majestic_coin", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.ScateCamera",
				new AnimationData("majestic_animations_props_26", "skate_update", 33, looped: true, allowSprint: false, 0, "skate_update", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_skate_vhs_cam", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_skate", "majestic_animations_props_26", "skate_update_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Champinos",
				new AnimationData("majestic_animations_dances_12", "champions", 1, looped: true, allowSprint: false, 0, "champions_speed")
			},
			{
				"animations.list.RPG",
				new AnimationData("majestic_animations_dances_12", "rpg", 1, looped: true, allowSprint: false, 0, "rpg_rpg")
			},
			{
				"animations.list.BoxingPear",
				new AnimationData("majestic_animations_props_27", "boxing_training", 1, looped: true, allowSprint: false, 0, "boxing_training", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_boxing_pear", "majestic_animations_props_27", "boxing_training_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.MakeTheFish",
				new AnimationData("majestic_animations_props_27", "squibbly", 1, looped: true, allowSprint: false, 0, "squibbly_rod", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_squibbly_rod", "majestic_animations_props_27", "squibbly_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Spray",
				new AnimationData("majestic_animations_props_27", "tagger_groove", 1, looped: true, allowSprint: false, 0, "tagger_groove", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_tagger_spray", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_tagger_spray", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Campfire",
				new AnimationData("majestic_animations_props_27", "campfire_starter", 1, looped: true, allowSprint: false, 0, "campfire", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_campfire_starter", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.CupSnack",
				new AnimationData("majestic_animations_props_27", "cup_snack", 49, looped: true, allowSprint: false, 0, "allen_snack", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_cup_snack", "majestic_animations_props_27", "cup_snack_prop", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.BigGuy",
				new AnimationData("majestic_animations_24", "big_guy", 1, looped: true, allowSprint: false, 0, "big_guy")
			},
			{
				"animations.list.BlackBeatles",
				new AnimationData("majestic_animations_24", "black_beatles", 1, looped: true, allowSprint: false, 0, "black_beatles")
			},
			{
				"animations.list.Brightside",
				new AnimationData("majestic_animations_24", "brightside", 1, looped: true, allowSprint: false, 0, "brightside")
			},
			{
				"animations.list.Cinderella",
				new AnimationData("majestic_animations_24", "feelin_royal", 1, looped: true, allowSprint: false, 0, "feelin_royal")
			},
			{
				"animations.list.Unavailable",
				new AnimationData("majestic_animations_24", "im_out", 1, looped: true, allowSprint: false, 0, "im_out")
			},
			{
				"animations.list.PutMeFit",
				new AnimationData("majestic_animations_24", "luxe_fit", 1, looped: true, allowSprint: false, 0, "luxe_fit")
			},
			{
				"animations.list.MidnightSun",
				new AnimationData("majestic_animations_24", "midnigt_sun", 1, looped: true, allowSprint: false, 0, "midnight_sun")
			},
			{
				"animations.list.Move",
				new AnimationData("majestic_animations_24", "move_adapted", 1, looped: true, allowSprint: false, 0, "move_adapted")
			},
			{
				"animations.list.Groove",
				new AnimationData("majestic_animations_24", "potted_groot", 1, looped: true, allowSprint: false, 0, "potted_groot")
			},
			{
				"animations.list.Ransom",
				new AnimationData("majestic_animations_24", "ransom", 1, looped: true, allowSprint: false, 0, "ransom")
			},
			{
				"animations.list.BoomBoom",
				new AnimationData("majestic_animations_24", "ratata", 1, looped: true, allowSprint: false, 0, "ratata")
			},
			{
				"animations.list.TopTier",
				new AnimationData("majestic_animations_24", "sprite_party", 1, looped: true, allowSprint: false, 0, "sprite_party")
			},
			{
				"animations.list.Timeless",
				new AnimationData("majestic_animations_24", "timeless", 1, looped: true, allowSprint: false, 0, "timeless")
			},
			{
				"animations.list.Concert",
				new AnimationData("majestic_animations_props_27", "concerto", 1, looped: true, allowSprint: false, 500, "concert", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_concerto_2", "", "", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("mj_concerto_1", "", "", 60309, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f)),
					new AnimationPropsData("ex_mp_h_din_chair_12", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.SchoolTable",
				new AnimationData("majestic_animations_props_27", "school_table", 1, looped: true, allowSprint: false, 500, "pick_me", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_school_table", "", "", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.OrigamiBird",
				new AnimationData("majestic_animations_props_27", "origami_bird", 1, looped: true, allowSprint: false, 500, "origami_bird", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_origami_bird", "majestic_animations_props_27", "origami_bird_prop", 28422, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Houdini",
				new AnimationData("majestic_animations_props_27", "houdini_player", 1, looped: true, allowSprint: false, 0, "houdini", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_houdini", "majestic_animations_props_27", "houdini_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"animations.list.Wheel",
				new AnimationData("majestic_animations_props_27", "pitcycle_player", 33, looped: true, allowSprint: false, 0, "pitcycle", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_pitcycle", "majestic_animations_props_27", "pitcycle_prop", 56604, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			}
		}),
		new AnimationCategoryData("Звуки", "sounds", new Dictionary<string, AnimationData>
		{
			{
				"mediaSounds.list.wayking",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/wayking", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.eat_apples",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/eat_apples", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.feelSorryKid",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/feelSorryKid", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.phahahaha",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/phahahaha", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.soonBan",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/soonBan", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.collectTears",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/collectTears", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.realSorryNoLoad",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/realSorryNoLoad", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.whatsSayEnjoyGame",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/whatsSayEnjoyGame", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.whatWrong",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/whatWrong", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.kissedYou",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/kissedYou", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.howMuch",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/howMuch", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.seeInCourt",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/seeInCourt", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.notViolateServerRules",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/notViolateServerRules", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.really",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/really", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.ewooomatiz",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/ewooomatiz", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.waitwaitwait",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/waitwaitwait", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.ohsogood",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/ohsogood", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.goodwillbad",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/goodwillbad", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.whatbastard",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/whatbastard", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.nononobrother",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/nononobrother", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.Greathaha",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/Greathaha", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.guilty",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/guilty", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.communitytoxics",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/communitytoxics", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.coolbutno",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/coolbutno", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.donotdo",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/donotdo", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.notunderstand",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/notunderstand", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.deathlife",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/deathlife", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.boyterritory",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/boyterritory", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.Yeahbuddy",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/Yeahbuddy", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.Tylerdisappeared",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/Tylerdisappeared", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.snipedflight",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/snipedflight", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.sadcrying",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/sadcrying", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.gojosatoruarrived",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/gojosatoruarrived", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.bell",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/bell", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.hushboy",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/hushboy", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.generator",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/generator", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.fiftytwo",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/fiftytwo", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.amogus",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/amogus", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.sleep",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/sleep", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.donk",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/donk", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.mood",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/mood", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.paris",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/paris", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.music",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/music", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.sadmeowmeow",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/sadmeowmeow", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.old",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/old", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.orizzsounds",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/orizzsounds", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.onyourknees",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/onyourknees", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.goodmorning",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/goodmorning", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.getup",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/getup", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.mutually",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/mutually", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.concertkishlakhere",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/concertkishlakhere", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.boogotscared",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/boogotscared", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.thisworldisforme",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/thisworldisforme", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.teawithsugar",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/teawithsugar", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.takingaway",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/takingaway", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.situation",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/situation", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.vovchik",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/vovchik", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.troubletrouble",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/troubletrouble", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.ohIshouldnthave",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/ohIshouldnthave", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.catlaugh",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/catlaugh", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.legend",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/legend", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.genius",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/genius", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.whereweneed",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/whereweneed", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.chillguy",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/chillguy", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.lapolicia",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/lapolicia", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.richmillionaire",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/richmillionaire", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.tecnologia",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/tecnologia", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.clockticking",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/clockticking", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.believeyourself",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/believeyourself", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.deardiary",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/deardiary", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.wasslapped",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/wasslapped", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.blahblahblue",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/blahblahblue", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.darknight",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/darknight", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.wiwiwi",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/wiwiwi", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.proveit",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/proveit", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.sorrybutno",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/sorrybutno", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.decide",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/decide", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.havecriedtoo",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/havecriedtoo", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.calltaxi",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/calltaxi", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.generallysong",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/generallysong", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.plankton",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/plankton", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.dumpedbrother",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/dumpedbrother", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.homewalter",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/homewalter", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.stopnotpleased",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/stopnotpleased", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.norush",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/norush", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.checkdemo",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/checkdemo", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.strawberrybanana",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/strawberrybanana", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.wayyouwalk",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/wayyouwalk", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.groupsite",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/groupsite", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.givehelicopter",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/givehelicopter", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.nolikemood",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/nolikemood", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			},
			{
				"mediaSounds.list.withoutbreathing",
				new AnimationData("majestic_animations_props_7", "silence_speaker", 49, looped: false, allowSprint: false, 250, "mediaSounds/withoutbreathing", new List<AnimationPropsData>
				{
					new AnimationPropsData("mj_silence_speaker", "", "", 36029, new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f))
				})
			}
		})
	};
}
