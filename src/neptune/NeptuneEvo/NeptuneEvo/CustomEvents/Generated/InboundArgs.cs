using System;
using Redage.SDK;

namespace NeptuneEvo.CustomEvents.Generated;

public static class InboundArgs
{
	public sealed class acceptArgs
	{
		public static bool TryParse(object[] wire, out acceptArgs dto, out string error)
		{
			error = null;
			acceptArgs acceptArgs2 = new acceptArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = acceptArgs2;
			return true;
		}
	}

	public sealed class acceptEditArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public float A5 { get; set; }

		public static bool TryParse(object[] wire, out acceptEditArgs dto, out string error)
		{
			error = null;
			acceptEditArgs acceptEditArgs2 = new acceptEditArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			acceptEditArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			acceptEditArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			acceptEditArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			acceptEditArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			acceptEditArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			acceptEditArgs2.A5 = value6;
			dto = acceptEditArgs2;
			return true;
		}
	}

	public sealed class acceptPressedArgs
	{
		public static bool TryParse(object[] wire, out acceptPressedArgs dto, out string error)
		{
			error = null;
			acceptPressedArgs acceptPressedArgs2 = new acceptPressedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = acceptPressedArgs2;
			return true;
		}
	}

	public sealed class aclearArgs
	{
		public static bool TryParse(object[] wire, out aclearArgs dto, out string error)
		{
			error = null;
			aclearArgs aclearArgs2 = new aclearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = aclearArgs2;
			return true;
		}
	}

	public sealed class acreloadArgs
	{
		public static bool TryParse(object[] wire, out acreloadArgs dto, out string error)
		{
			error = null;
			acreloadArgs acreloadArgs2 = new acreloadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = acreloadArgs2;
			return true;
		}
	}

	public sealed class acrulesArgs
	{
		public static bool TryParse(object[] wire, out acrulesArgs dto, out string error)
		{
			error = null;
			acrulesArgs acrulesArgs2 = new acrulesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = acrulesArgs2;
			return true;
		}
	}

	public sealed class acrulesetArgs
	{
		public static bool TryParse(object[] wire, out acrulesetArgs dto, out string error)
		{
			error = null;
			acrulesetArgs acrulesetArgs2 = new acrulesetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = acrulesetArgs2;
			return true;
		}
	}

	public sealed class activeArgs
	{
		public static bool TryParse(object[] wire, out activeArgs dto, out string error)
		{
			error = null;
			activeArgs activeArgs2 = new activeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = activeArgs2;
			return true;
		}
	}

	public sealed class add_voice_listenerArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out add_voice_listenerArgs dto, out string error)
		{
			error = null;
			add_voice_listenerArgs add_voice_listenerArgs2 = new add_voice_listenerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			add_voice_listenerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = add_voice_listenerArgs2;
			return true;
		}
	}

	public sealed class add_voice_listenersArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out add_voice_listenersArgs dto, out string error)
		{
			error = null;
			add_voice_listenersArgs add_voice_listenersArgs2 = new add_voice_listenersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			add_voice_listenersArgs2.A0 = value;
			dto = add_voice_listenersArgs2;
			return true;
		}
	}

	public sealed class addallfreepropertytoauctionArgs
	{
		public static bool TryParse(object[] wire, out addallfreepropertytoauctionArgs dto, out string error)
		{
			error = null;
			addallfreepropertytoauctionArgs addallfreepropertytoauctionArgs2 = new addallfreepropertytoauctionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = addallfreepropertytoauctionArgs2;
			return true;
		}
	}

	public sealed class additemArgs
	{
		public static bool TryParse(object[] wire, out additemArgs dto, out string error)
		{
			error = null;
			additemArgs additemArgs2 = new additemArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = additemArgs2;
			return true;
		}
	}

	public sealed class addpropretytoauctionArgs
	{
		public static bool TryParse(object[] wire, out addpropretytoauctionArgs dto, out string error)
		{
			error = null;
			addpropretytoauctionArgs addpropretytoauctionArgs2 = new addpropretytoauctionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = addpropretytoauctionArgs2;
			return true;
		}
	}

	public sealed class addRadioArgs
	{
		public static bool TryParse(object[] wire, out addRadioArgs dto, out string error)
		{
			error = null;
			addRadioArgs addRadioArgs2 = new addRadioArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = addRadioArgs2;
			return true;
		}
	}

	public sealed class addreport_jsonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out addreport_jsonArgs dto, out string error)
		{
			error = null;
			addreport_jsonArgs addreport_jsonArgs2 = new addreport_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			addreport_jsonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = addreport_jsonArgs2;
			return true;
		}
	}

	public sealed class addwhitelistipArgs
	{
		public static bool TryParse(object[] wire, out addwhitelistipArgs dto, out string error)
		{
			error = null;
			addwhitelistipArgs addwhitelistipArgs2 = new addwhitelistipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = addwhitelistipArgs2;
			return true;
		}
	}

	public sealed class adelactionArgs
	{
		public static bool TryParse(object[] wire, out adelactionArgs dto, out string error)
		{
			error = null;
			adelactionArgs adelactionArgs2 = new adelactionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = adelactionArgs2;
			return true;
		}
	}

	public sealed class adelactionallArgs
	{
		public static bool TryParse(object[] wire, out adelactionallArgs dto, out string error)
		{
			error = null;
			adelactionallArgs adelactionallArgs2 = new adelactionallArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = adelactionallArgs2;
			return true;
		}
	}

	public sealed class admin_aclear_capArgs
	{
		public static bool TryParse(object[] wire, out admin_aclear_capArgs dto, out string error)
		{
			error = null;
			admin_aclear_capArgs admin_aclear_capArgs2 = new admin_aclear_capArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_aclear_capArgs2;
			return true;
		}
	}

	public sealed class admin_chat_senior_minArgs
	{
		public static bool TryParse(object[] wire, out admin_chat_senior_minArgs dto, out string error)
		{
			error = null;
			admin_chat_senior_minArgs admin_chat_senior_minArgs2 = new admin_chat_senior_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_chat_senior_minArgs2;
			return true;
		}
	}

	public sealed class admin_director_levelArgs
	{
		public static bool TryParse(object[] wire, out admin_director_levelArgs dto, out string error)
		{
			error = null;
			admin_director_levelArgs admin_director_levelArgs2 = new admin_director_levelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_director_levelArgs2;
			return true;
		}
	}

	public sealed class admin_global_direct_minArgs
	{
		public static bool TryParse(object[] wire, out admin_global_direct_minArgs dto, out string error)
		{
			error = null;
			admin_global_direct_minArgs admin_global_direct_minArgs2 = new admin_global_direct_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_global_direct_minArgs2;
			return true;
		}
	}

	public sealed class admin_global_wordfilter_bypass_minArgs
	{
		public static bool TryParse(object[] wire, out admin_global_wordfilter_bypass_minArgs dto, out string error)
		{
			error = null;
			admin_global_wordfilter_bypass_minArgs admin_global_wordfilter_bypass_minArgs2 = new admin_global_wordfilter_bypass_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_global_wordfilter_bypass_minArgs2;
			return true;
		}
	}

	public sealed class admin_msg_wordfilter_bypass_minArgs
	{
		public static bool TryParse(object[] wire, out admin_msg_wordfilter_bypass_minArgs dto, out string error)
		{
			error = null;
			admin_msg_wordfilter_bypass_minArgs admin_msg_wordfilter_bypass_minArgs2 = new admin_msg_wordfilter_bypass_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_msg_wordfilter_bypass_minArgs2;
			return true;
		}
	}

	public sealed class admin_punish_cap_tier1Args
	{
		public static bool TryParse(object[] wire, out admin_punish_cap_tier1Args dto, out string error)
		{
			error = null;
			admin_punish_cap_tier1Args admin_punish_cap_tier1Args2 = new admin_punish_cap_tier1Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_punish_cap_tier1Args2;
			return true;
		}
	}

	public sealed class admin_punish_cap_tier2Args
	{
		public static bool TryParse(object[] wire, out admin_punish_cap_tier2Args dto, out string error)
		{
			error = null;
			admin_punish_cap_tier2Args admin_punish_cap_tier2Args2 = new admin_punish_cap_tier2Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_punish_cap_tier2Args2;
			return true;
		}
	}

	public sealed class admin_punish_tier1_max_levelArgs
	{
		public static bool TryParse(object[] wire, out admin_punish_tier1_max_levelArgs dto, out string error)
		{
			error = null;
			admin_punish_tier1_max_levelArgs admin_punish_tier1_max_levelArgs2 = new admin_punish_tier1_max_levelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_punish_tier1_max_levelArgs2;
			return true;
		}
	}

	public sealed class admin_closereportArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out admin_closereportArgs dto, out string error)
		{
			error = null;
			admin_closereportArgs admin_closereportArgs2 = new admin_closereportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			admin_closereportArgs2.A0 = value;
			dto = admin_closereportArgs2;
			return true;
		}
	}

	public sealed class admin_spmenu_closeArgs
	{
		public static bool TryParse(object[] wire, out admin_spmenu_closeArgs dto, out string error)
		{
			error = null;
			admin_spmenu_closeArgs admin_spmenu_closeArgs2 = new admin_spmenu_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_spmenu_closeArgs2;
			return true;
		}
	}

	public sealed class admin_spmenu_leftArgs
	{
		public static bool TryParse(object[] wire, out admin_spmenu_leftArgs dto, out string error)
		{
			error = null;
			admin_spmenu_leftArgs admin_spmenu_leftArgs2 = new admin_spmenu_leftArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_spmenu_leftArgs2;
			return true;
		}
	}

	public sealed class admin_spmenu_rightArgs
	{
		public static bool TryParse(object[] wire, out admin_spmenu_rightArgs dto, out string error)
		{
			error = null;
			admin_spmenu_rightArgs admin_spmenu_rightArgs2 = new admin_spmenu_rightArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_spmenu_rightArgs2;
			return true;
		}
	}

	public sealed class admin_spmenu_updateArgs
	{
		public static bool TryParse(object[] wire, out admin_spmenu_updateArgs dto, out string error)
		{
			error = null;
			admin_spmenu_updateArgs admin_spmenu_updateArgs2 = new admin_spmenu_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = admin_spmenu_updateArgs2;
			return true;
		}
	}

	public sealed class admin_tpWaypointArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out admin_tpWaypointArgs dto, out string error)
		{
			error = null;
			admin_tpWaypointArgs admin_tpWaypointArgs2 = new admin_tpWaypointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			admin_tpWaypointArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			admin_tpWaypointArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			admin_tpWaypointArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			admin_tpWaypointArgs2.A3 = value4;
			dto = admin_tpWaypointArgs2;
			return true;
		}
	}

	public sealed class admin_worldFly_exitArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out admin_worldFly_exitArgs dto, out string error)
		{
			error = null;
			admin_worldFly_exitArgs admin_worldFly_exitArgs2 = new admin_worldFly_exitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			admin_worldFly_exitArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			admin_worldFly_exitArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			admin_worldFly_exitArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			admin_worldFly_exitArgs2.A3 = value4;
			dto = admin_worldFly_exitArgs2;
			return true;
		}
	}

	public sealed class adminsArgs
	{
		public static bool TryParse(object[] wire, out adminsArgs dto, out string error)
		{
			error = null;
			adminsArgs adminsArgs2 = new adminsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = adminsArgs2;
			return true;
		}
	}

	public sealed class afuelArgs
	{
		public static bool TryParse(object[] wire, out afuelArgs dto, out string error)
		{
			error = null;
			afuelArgs afuelArgs2 = new afuelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = afuelArgs2;
			return true;
		}
	}

	public sealed class afuel_bypass_limitArgs
	{
		public static bool TryParse(object[] wire, out afuel_bypass_limitArgs dto, out string error)
		{
			error = null;
			afuel_bypass_limitArgs afuel_bypass_limitArgs2 = new afuel_bypass_limitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = afuel_bypass_limitArgs2;
			return true;
		}
	}

	public sealed class aglArgs
	{
		public static bool TryParse(object[] wire, out aglArgs dto, out string error)
		{
			error = null;
			aglArgs aglArgs2 = new aglArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = aglArgs2;
			return true;
		}
	}

	public sealed class agmArgs
	{
		public static bool TryParse(object[] wire, out agmArgs dto, out string error)
		{
			error = null;
			agmArgs agmArgs2 = new agmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = agmArgs2;
			return true;
		}
	}

	public sealed class agpsArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out agpsArgs dto, out string error)
		{
			error = null;
			agpsArgs agpsArgs2 = new agpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			agpsArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			agpsArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			agpsArgs2.A2 = value3;
			dto = agpsArgs2;
			return true;
		}
	}

	public sealed class AirdropChangeLockStatusArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out AirdropChangeLockStatusArgs dto, out string error)
		{
			error = null;
			AirdropChangeLockStatusArgs airdropChangeLockStatusArgs = new AirdropChangeLockStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			airdropChangeLockStatusArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			airdropChangeLockStatusArgs.A1 = value2;
			dto = airdropChangeLockStatusArgs;
			return true;
		}
	}

	public sealed class AirdropChangePlayerDimensionArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out AirdropChangePlayerDimensionArgs dto, out string error)
		{
			error = null;
			AirdropChangePlayerDimensionArgs airdropChangePlayerDimensionArgs = new AirdropChangePlayerDimensionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			airdropChangePlayerDimensionArgs.A0 = value;
			dto = airdropChangePlayerDimensionArgs;
			return true;
		}
	}

	public sealed class airsoft_createLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public object A4 { get; set; }

		public object A5 { get; set; }

		public static bool TryParse(object[] wire, out airsoft_createLobby_clientArgs dto, out string error)
		{
			error = null;
			airsoft_createLobby_clientArgs airsoft_createLobby_clientArgs2 = new airsoft_createLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			airsoft_createLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			airsoft_createLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			airsoft_createLobby_clientArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			airsoft_createLobby_clientArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			airsoft_createLobby_clientArgs2.A4 = ((wire.Length > 4) ? wire[4] : null);
			airsoft_createLobby_clientArgs2.A5 = ((wire.Length > 5) ? wire[5] : null);
			dto = airsoft_createLobby_clientArgs2;
			return true;
		}
	}

	public sealed class airsoft_createLobby_serverArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public static bool TryParse(object[] wire, out airsoft_createLobby_serverArgs dto, out string error)
		{
			error = null;
			airsoft_createLobby_serverArgs airsoft_createLobby_serverArgs2 = new airsoft_createLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			airsoft_createLobby_serverArgs2.A5 = value6;
			dto = airsoft_createLobby_serverArgs2;
			return true;
		}
	}

	public sealed class airsoft_joinLobby_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out airsoft_joinLobby_clientArgs dto, out string error)
		{
			error = null;
			airsoft_joinLobby_clientArgs airsoft_joinLobby_clientArgs2 = new airsoft_joinLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			airsoft_joinLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = airsoft_joinLobby_clientArgs2;
			return true;
		}
	}

	public sealed class airsoft_joinLobby_serverArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out airsoft_joinLobby_serverArgs dto, out string error)
		{
			error = null;
			airsoft_joinLobby_serverArgs airsoft_joinLobby_serverArgs2 = new airsoft_joinLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			airsoft_joinLobby_serverArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			airsoft_joinLobby_serverArgs2.A1 = value2;
			dto = airsoft_joinLobby_serverArgs2;
			return true;
		}
	}

	public sealed class airsoft_joinPrivateLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out airsoft_joinPrivateLobby_clientArgs dto, out string error)
		{
			error = null;
			airsoft_joinPrivateLobby_clientArgs airsoft_joinPrivateLobby_clientArgs2 = new airsoft_joinPrivateLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			airsoft_joinPrivateLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			airsoft_joinPrivateLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = airsoft_joinPrivateLobby_clientArgs2;
			return true;
		}
	}

	public sealed class airsoft_respawnPlayerArgs
	{
		public static bool TryParse(object[] wire, out airsoft_respawnPlayerArgs dto, out string error)
		{
			error = null;
			airsoft_respawnPlayerArgs airsoft_respawnPlayerArgs2 = new airsoft_respawnPlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = airsoft_respawnPlayerArgs2;
			return true;
		}
	}

	public sealed class allArgs
	{
		public static bool TryParse(object[] wire, out allArgs dto, out string error)
		{
			error = null;
			allArgs allArgs2 = new allArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = allArgs2;
			return true;
		}
	}

	public sealed class alogArgs
	{
		public static bool TryParse(object[] wire, out alogArgs dto, out string error)
		{
			error = null;
			alogArgs alogArgs2 = new alogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = alogArgs2;
			return true;
		}
	}

	public sealed class aloginArgs
	{
		public static bool TryParse(object[] wire, out aloginArgs dto, out string error)
		{
			error = null;
			aloginArgs aloginArgs2 = new aloginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = aloginArgs2;
			return true;
		}
	}

	public sealed class alogoutArgs
	{
		public static bool TryParse(object[] wire, out alogoutArgs dto, out string error)
		{
			error = null;
			alogoutArgs alogoutArgs2 = new alogoutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = alogoutArgs2;
			return true;
		}
	}

	public sealed class animationEventArgs
	{
		public bool A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out animationEventArgs dto, out string error)
		{
			error = null;
			animationEventArgs e = new animationEventArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			e.A3 = value4;
			dto = e;
			return true;
		}
	}

	public sealed class arankArgs
	{
		public static bool TryParse(object[] wire, out arankArgs dto, out string error)
		{
			error = null;
			arankArgs arankArgs2 = new arankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = arankArgs2;
			return true;
		}
	}

	public sealed class armor_skinArgs
	{
		public static bool TryParse(object[] wire, out armor_skinArgs dto, out string error)
		{
			error = null;
			armor_skinArgs armor_skinArgs2 = new armor_skinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = armor_skinArgs2;
			return true;
		}
	}

	public sealed class armygunArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out armygunArgs dto, out string error)
		{
			error = null;
			armygunArgs armygunArgs2 = new armygunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			armygunArgs2.A0 = value;
			dto = armygunArgs2;
			return true;
		}
	}

	public sealed class armygunsArgs
	{
		public static bool TryParse(object[] wire, out armygunsArgs dto, out string error)
		{
			error = null;
			armygunsArgs armygunsArgs2 = new armygunsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = armygunsArgs2;
			return true;
		}
	}

	public sealed class asmsArgs
	{
		public static bool TryParse(object[] wire, out asmsArgs dto, out string error)
		{
			error = null;
			asmsArgs asmsArgs2 = new asmsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = asmsArgs2;
			return true;
		}
	}

	public sealed class attArgs
	{
		public static bool TryParse(object[] wire, out attArgs dto, out string error)
		{
			error = null;
			attArgs attArgs2 = new attArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = attArgs2;
			return true;
		}
	}

	public sealed class attach_soundArgs
	{
		public static bool TryParse(object[] wire, out attach_soundArgs dto, out string error)
		{
			error = null;
			attach_soundArgs attach_soundArgs2 = new attach_soundArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = attach_soundArgs2;
			return true;
		}
	}

	public sealed class attacker_forfeitArgs
	{
		public static bool TryParse(object[] wire, out attacker_forfeitArgs dto, out string error)
		{
			error = null;
			attacker_forfeitArgs attacker_forfeitArgs2 = new attacker_forfeitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = attacker_forfeitArgs2;
			return true;
		}
	}

	public sealed class authcodeArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out authcodeArgs dto, out string error)
		{
			error = null;
			authcodeArgs authcodeArgs2 = new authcodeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			authcodeArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			authcodeArgs2.A1 = value2;
			dto = authcodeArgs2;
			return true;
		}
	}

	public sealed class autoArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out autoArgs dto, out string error)
		{
			error = null;
			autoArgs autoArgs2 = new autoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			autoArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			autoArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = autoArgs2;
			return true;
		}
	}

	public sealed class AutoroomGosBuyArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out AutoroomGosBuyArgs dto, out string error)
		{
			error = null;
			AutoroomGosBuyArgs autoroomGosBuyArgs = new AutoroomGosBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			autoroomGosBuyArgs.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			autoroomGosBuyArgs.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			autoroomGosBuyArgs.A2 = value3;
			dto = autoroomGosBuyArgs;
			return true;
		}
	}

	public sealed class AutoroomGosDonateBuyArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out AutoroomGosDonateBuyArgs dto, out string error)
		{
			error = null;
			AutoroomGosDonateBuyArgs autoroomGosDonateBuyArgs = new AutoroomGosDonateBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			autoroomGosDonateBuyArgs.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			autoroomGosDonateBuyArgs.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			autoroomGosDonateBuyArgs.A2 = value3;
			dto = autoroomGosDonateBuyArgs;
			return true;
		}
	}

	public sealed class banArgs
	{
		public static bool TryParse(object[] wire, out banArgs dto, out string error)
		{
			error = null;
			banArgs banArgs2 = new banArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = banArgs2;
			return true;
		}
	}

	public sealed class bankSystem_actionArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out bankSystem_actionArgs dto, out string error)
		{
			error = null;
			bankSystem_actionArgs bankSystem_actionArgs2 = new bankSystem_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			bankSystem_actionArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			bankSystem_actionArgs2.A1 = value2;
			dto = bankSystem_actionArgs2;
			return true;
		}
	}

	public sealed class bankSystem_refreshArgs
	{
		public static bool TryParse(object[] wire, out bankSystem_refreshArgs dto, out string error)
		{
			error = null;
			bankSystem_refreshArgs bankSystem_refreshArgs2 = new bankSystem_refreshArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bankSystem_refreshArgs2;
			return true;
		}
	}

	public sealed class banloginArgs
	{
		public static bool TryParse(object[] wire, out banloginArgs dto, out string error)
		{
			error = null;
			banloginArgs banloginArgs2 = new banloginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = banloginArgs2;
			return true;
		}
	}

	public sealed class banmpArgs
	{
		public static bool TryParse(object[] wire, out banmpArgs dto, out string error)
		{
			error = null;
			banmpArgs banmpArgs2 = new banmpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = banmpArgs2;
			return true;
		}
	}

	public sealed class bansyncArgs
	{
		public static bool TryParse(object[] wire, out bansyncArgs dto, out string error)
		{
			error = null;
			bansyncArgs bansyncArgs2 = new bansyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bansyncArgs2;
			return true;
		}
	}

	public sealed class base_evtArgs
	{
		public static bool TryParse(object[] wire, out base_evtArgs dto, out string error)
		{
			error = null;
			base_evtArgs base_evtArgs2 = new base_evtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = base_evtArgs2;
			return true;
		}
	}

	public sealed class beltSelectedArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out beltSelectedArgs dto, out string error)
		{
			error = null;
			beltSelectedArgs beltSelectedArgs2 = new beltSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			beltSelectedArgs2.A0 = value;
			dto = beltSelectedArgs2;
			return true;
		}
	}

	public sealed class bikermisArgs
	{
		public static bool TryParse(object[] wire, out bikermisArgs dto, out string error)
		{
			error = null;
			bikermisArgs bikermisArgs2 = new bikermisArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bikermisArgs2;
			return true;
		}
	}

	public sealed class bindConfigGetArgs
	{
		public static bool TryParse(object[] wire, out bindConfigGetArgs dto, out string error)
		{
			error = null;
			bindConfigGetArgs bindConfigGetArgs2 = new bindConfigGetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bindConfigGetArgs2;
			return true;
		}
	}

	public sealed class bindConfigSaveArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out bindConfigSaveArgs dto, out string error)
		{
			error = null;
			bindConfigSaveArgs bindConfigSaveArgs2 = new bindConfigSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			bindConfigSaveArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			bindConfigSaveArgs2.A1 = value2;
			dto = bindConfigSaveArgs2;
			return true;
		}
	}

	public sealed class bindConfigSaveAllArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out bindConfigSaveAllArgs dto, out string error)
		{
			error = null;
			bindConfigSaveAllArgs bindConfigSaveAllArgs2 = new bindConfigSaveAllArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			bindConfigSaveAllArgs2.A0 = value;
			dto = bindConfigSaveAllArgs2;
			return true;
		}
	}

	public sealed class bindConfigSaveGroupArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out bindConfigSaveGroupArgs dto, out string error)
		{
			error = null;
			bindConfigSaveGroupArgs bindConfigSaveGroupArgs2 = new bindConfigSaveGroupArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			bindConfigSaveGroupArgs2.A0 = value;
			dto = bindConfigSaveGroupArgs2;
			return true;
		}
	}

	public sealed class bkr_prop_biker_gcase_sArgs
	{
		public static bool TryParse(object[] wire, out bkr_prop_biker_gcase_sArgs dto, out string error)
		{
			error = null;
			bkr_prop_biker_gcase_sArgs bkr_prop_biker_gcase_sArgs2 = new bkr_prop_biker_gcase_sArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bkr_prop_biker_gcase_sArgs2;
			return true;
		}
	}

	public sealed class bonussyncArgs
	{
		public static bool TryParse(object[] wire, out bonussyncArgs dto, out string error)
		{
			error = null;
			bonussyncArgs bonussyncArgs2 = new bonussyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bonussyncArgs2;
			return true;
		}
	}

	public sealed class browserDomReadyArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out browserDomReadyArgs dto, out string error)
		{
			error = null;
			browserDomReadyArgs browserDomReadyArgs2 = new browserDomReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			browserDomReadyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = browserDomReadyArgs2;
			return true;
		}
	}

	public sealed class bsearchArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out bsearchArgs dto, out string error)
		{
			error = null;
			bsearchArgs bsearchArgs2 = new bsearchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			bsearchArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = bsearchArgs2;
			return true;
		}
	}

	public sealed class Builder_EndMinigameArgs
	{
		public static bool TryParse(object[] wire, out Builder_EndMinigameArgs dto, out string error)
		{
			error = null;
			Builder_EndMinigameArgs builder_EndMinigameArgs = new Builder_EndMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = builder_EndMinigameArgs;
			return true;
		}
	}

	public sealed class BUS_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out BUS_RENT_PEDArgs dto, out string error)
		{
			error = null;
			BUS_RENT_PEDArgs bUS_RENT_PEDArgs = new BUS_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = bUS_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class buyAutoArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out buyAutoArgs dto, out string error)
		{
			error = null;
			buyAutoArgs buyAutoArgs2 = new buyAutoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			buyAutoArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = buyAutoArgs2;
			return true;
		}
	}

	public sealed class buyNewSlotArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out buyNewSlotArgs dto, out string error)
		{
			error = null;
			buyNewSlotArgs buyNewSlotArgs2 = new buyNewSlotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			buyNewSlotArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = buyNewSlotArgs2;
			return true;
		}
	}

	public sealed class camArgs
	{
		public static bool TryParse(object[] wire, out camArgs dto, out string error)
		{
			error = null;
			camArgs camArgs2 = new camArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = camArgs2;
			return true;
		}
	}

	public sealed class camera_closeArgs
	{
		public static bool TryParse(object[] wire, out camera_closeArgs dto, out string error)
		{
			error = null;
			camera_closeArgs camera_closeArgs2 = new camera_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = camera_closeArgs2;
			return true;
		}
	}

	public sealed class camera_freemodeArgs
	{
		public static bool TryParse(object[] wire, out camera_freemodeArgs dto, out string error)
		{
			error = null;
			camera_freemodeArgs camera_freemodeArgs2 = new camera_freemodeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = camera_freemodeArgs2;
			return true;
		}
	}

	public sealed class camera_openArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out camera_openArgs dto, out string error)
		{
			error = null;
			camera_openArgs camera_openArgs2 = new camera_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			camera_openArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = camera_openArgs2;
			return true;
		}
	}

	public sealed class camera_screenArgs
	{
		public static bool TryParse(object[] wire, out camera_screenArgs dto, out string error)
		{
			error = null;
			camera_screenArgs camera_screenArgs2 = new camera_screenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = camera_screenArgs2;
			return true;
		}
	}

	public sealed class camtimeArgs
	{
		public static bool TryParse(object[] wire, out camtimeArgs dto, out string error)
		{
			error = null;
			camtimeArgs camtimeArgs2 = new camtimeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = camtimeArgs2;
			return true;
		}
	}

	public sealed class cancelBodyArgs
	{
		public static bool TryParse(object[] wire, out cancelBodyArgs dto, out string error)
		{
			error = null;
			cancelBodyArgs cancelBodyArgs2 = new cancelBodyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cancelBodyArgs2;
			return true;
		}
	}

	public sealed class cancelClothesArgs
	{
		public static bool TryParse(object[] wire, out cancelClothesArgs dto, out string error)
		{
			error = null;
			cancelClothesArgs cancelClothesArgs2 = new cancelClothesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cancelClothesArgs2;
			return true;
		}
	}

	public sealed class cancelEditArgs
	{
		public static bool TryParse(object[] wire, out cancelEditArgs dto, out string error)
		{
			error = null;
			cancelEditArgs cancelEditArgs2 = new cancelEditArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cancelEditArgs2;
			return true;
		}
	}

	public sealed class cancelPressedArgs
	{
		public static bool TryParse(object[] wire, out cancelPressedArgs dto, out string error)
		{
			error = null;
			cancelPressedArgs cancelPressedArgs2 = new cancelPressedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cancelPressedArgs2;
			return true;
		}
	}

	public sealed class carcouponArgs
	{
		public static bool TryParse(object[] wire, out carcouponArgs dto, out string error)
		{
			error = null;
			carcouponArgs carcouponArgs2 = new carcouponArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = carcouponArgs2;
			return true;
		}
	}

	public sealed class carnumberArgs
	{
		public static bool TryParse(object[] wire, out carnumberArgs dto, out string error)
		{
			error = null;
			carnumberArgs carnumberArgs2 = new carnumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = carnumberArgs2;
			return true;
		}
	}

	public sealed class carroomBuyArgs
	{
		public static bool TryParse(object[] wire, out carroomBuyArgs dto, out string error)
		{
			error = null;
			carroomBuyArgs carroomBuyArgs2 = new carroomBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = carroomBuyArgs2;
			return true;
		}
	}

	public sealed class carroomCancelArgs
	{
		public static bool TryParse(object[] wire, out carroomCancelArgs dto, out string error)
		{
			error = null;
			carroomCancelArgs carroomCancelArgs2 = new carroomCancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = carroomCancelArgs2;
			return true;
		}
	}

	public sealed class carryAnimationsArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out carryAnimationsArgs dto, out string error)
		{
			error = null;
			carryAnimationsArgs carryAnimationsArgs2 = new carryAnimationsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			carryAnimationsArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			carryAnimationsArgs2.A1 = value2;
			dto = carryAnimationsArgs2;
			return true;
		}
	}

	public sealed class carryng_stopArgs
	{
		public static bool TryParse(object[] wire, out carryng_stopArgs dto, out string error)
		{
			error = null;
			carryng_stopArgs carryng_stopArgs2 = new carryng_stopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = carryng_stopArgs2;
			return true;
		}
	}

	public sealed class CasesUpdateArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out CasesUpdateArgs dto, out string error)
		{
			error = null;
			CasesUpdateArgs casesUpdateArgs = new CasesUpdateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			casesUpdateArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			casesUpdateArgs.A1 = value2;
			dto = casesUpdateArgs;
			return true;
		}
	}

	public sealed class casino_chnum_minArgs
	{
		public static bool TryParse(object[] wire, out casino_chnum_minArgs dto, out string error)
		{
			error = null;
			casino_chnum_minArgs casino_chnum_minArgs2 = new casino_chnum_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = casino_chnum_minArgs2;
			return true;
		}
	}

	public sealed class casino_cinum_minArgs
	{
		public static bool TryParse(object[] wire, out casino_cinum_minArgs dto, out string error)
		{
			error = null;
			casino_cinum_minArgs casino_cinum_minArgs2 = new casino_cinum_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = casino_cinum_minArgs2;
			return true;
		}
	}

	public sealed class casino_cnum_minArgs
	{
		public static bool TryParse(object[] wire, out casino_cnum_minArgs dto, out string error)
		{
			error = null;
			casino_cnum_minArgs casino_cnum_minArgs2 = new casino_cnum_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = casino_cnum_minArgs2;
			return true;
		}
	}

	public sealed class casinocarArgs
	{
		public static bool TryParse(object[] wire, out casinocarArgs dto, out string error)
		{
			error = null;
			casinocarArgs casinocarArgs2 = new casinocarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = casinocarArgs2;
			return true;
		}
	}

	public sealed class casinoPrizeVehicleArgs
	{
		public static bool TryParse(object[] wire, out casinoPrizeVehicleArgs dto, out string error)
		{
			error = null;
			casinoPrizeVehicleArgs casinoPrizeVehicleArgs2 = new casinoPrizeVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = casinoPrizeVehicleArgs2;
			return true;
		}
	}

	public sealed class cctvdomesArgs
	{
		public static bool TryParse(object[] wire, out cctvdomesArgs dto, out string error)
		{
			error = null;
			cctvdomesArgs cctvdomesArgs2 = new cctvdomesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cctvdomesArgs2;
			return true;
		}
	}

	public sealed class certificateArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out certificateArgs dto, out string error)
		{
			error = null;
			certificateArgs certificateArgs2 = new certificateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			certificateArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = certificateArgs2;
			return true;
		}
	}

	public sealed class changebizpriceArgs
	{
		public static bool TryParse(object[] wire, out changebizpriceArgs dto, out string error)
		{
			error = null;
			changebizpriceArgs changebizpriceArgs2 = new changebizpriceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changebizpriceArgs2;
			return true;
		}
	}

	public sealed class changebiztaxArgs
	{
		public static bool TryParse(object[] wire, out changebiztaxArgs dto, out string error)
		{
			error = null;
			changebiztaxArgs changebiztaxArgs2 = new changebiztaxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changebiztaxArgs2;
			return true;
		}
	}

	public sealed class changeBlipColorArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out changeBlipColorArgs dto, out string error)
		{
			error = null;
			changeBlipColorArgs changeBlipColorArgs2 = new changeBlipColorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			changeBlipColorArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			changeBlipColorArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = changeBlipColorArgs2;
			return true;
		}
	}

	public sealed class changehousepriceArgs
	{
		public static bool TryParse(object[] wire, out changehousepriceArgs dto, out string error)
		{
			error = null;
			changehousepriceArgs changehousepriceArgs2 = new changehousepriceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changehousepriceArgs2;
			return true;
		}
	}

	public sealed class changeresstockArgs
	{
		public static bool TryParse(object[] wire, out changeresstockArgs dto, out string error)
		{
			error = null;
			changeresstockArgs changeresstockArgs2 = new changeresstockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changeresstockArgs2;
			return true;
		}
	}

	public sealed class changestockArgs
	{
		public static bool TryParse(object[] wire, out changestockArgs dto, out string error)
		{
			error = null;
			changestockArgs changestockArgs2 = new changestockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changestockArgs2;
			return true;
		}
	}

	public sealed class changestock_moneyArgs
	{
		public static bool TryParse(object[] wire, out changestock_moneyArgs dto, out string error)
		{
			error = null;
			changestock_moneyArgs changestock_moneyArgs2 = new changestock_moneyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changestock_moneyArgs2;
			return true;
		}
	}

	public sealed class changeweapArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out changeweapArgs dto, out string error)
		{
			error = null;
			changeweapArgs changeweapArgs2 = new changeweapArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			changeweapArgs2.A0 = value;
			dto = changeweapArgs2;
			return true;
		}
	}

	public sealed class changeworkstockArgs
	{
		public static bool TryParse(object[] wire, out changeworkstockArgs dto, out string error)
		{
			error = null;
			changeworkstockArgs changeworkstockArgs2 = new changeworkstockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = changeworkstockArgs2;
			return true;
		}
	}

	public sealed class chatconfigArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out chatconfigArgs dto, out string error)
		{
			error = null;
			chatconfigArgs chatconfigArgs2 = new chatconfigArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			chatconfigArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = chatconfigArgs2;
			return true;
		}
	}

	public sealed class chatConfigSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out chatConfigSaveArgs dto, out string error)
		{
			error = null;
			chatConfigSaveArgs chatConfigSaveArgs2 = new chatConfigSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			chatConfigSaveArgs2.A0 = value;
			dto = chatConfigSaveArgs2;
			return true;
		}
	}

	public sealed class checkArgs
	{
		public static bool TryParse(object[] wire, out checkArgs dto, out string error)
		{
			error = null;
			checkArgs checkArgs2 = new checkArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkArgs2;
			return true;
		}
	}

	public sealed class CheckAirdropLockStatusArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out CheckAirdropLockStatusArgs dto, out string error)
		{
			error = null;
			CheckAirdropLockStatusArgs checkAirdropLockStatusArgs = new CheckAirdropLockStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			checkAirdropLockStatusArgs.A0 = value;
			dto = checkAirdropLockStatusArgs;
			return true;
		}
	}

	public sealed class checkClientSpecialVarsArgs
	{
		public static bool TryParse(object[] wire, out checkClientSpecialVarsArgs dto, out string error)
		{
			error = null;
			checkClientSpecialVarsArgs checkClientSpecialVarsArgs2 = new checkClientSpecialVarsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkClientSpecialVarsArgs2;
			return true;
		}
	}

	public sealed class checkdimArgs
	{
		public static bool TryParse(object[] wire, out checkdimArgs dto, out string error)
		{
			error = null;
			checkdimArgs checkdimArgs2 = new checkdimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkdimArgs2;
			return true;
		}
	}

	public sealed class checkinvArgs
	{
		public static bool TryParse(object[] wire, out checkinvArgs dto, out string error)
		{
			error = null;
			checkinvArgs checkinvArgs2 = new checkinvArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkinvArgs2;
			return true;
		}
	}

	public sealed class checkkillArgs
	{
		public static bool TryParse(object[] wire, out checkkillArgs dto, out string error)
		{
			error = null;
			checkkillArgs checkkillArgs2 = new checkkillArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkkillArgs2;
			return true;
		}
	}

	public sealed class CheckMatWarDropLockStatusArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out CheckMatWarDropLockStatusArgs dto, out string error)
		{
			error = null;
			CheckMatWarDropLockStatusArgs checkMatWarDropLockStatusArgs = new CheckMatWarDropLockStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			checkMatWarDropLockStatusArgs.A0 = value;
			dto = checkMatWarDropLockStatusArgs;
			return true;
		}
	}

	public sealed class checkmoneyArgs
	{
		public static bool TryParse(object[] wire, out checkmoneyArgs dto, out string error)
		{
			error = null;
			checkmoneyArgs checkmoneyArgs2 = new checkmoneyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkmoneyArgs2;
			return true;
		}
	}

	public sealed class checkNumberArgs
	{
		public static bool TryParse(object[] wire, out checkNumberArgs dto, out string error)
		{
			error = null;
			checkNumberArgs checkNumberArgs2 = new checkNumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkNumberArgs2;
			return true;
		}
	}

	public sealed class checkPersonArgs
	{
		public static bool TryParse(object[] wire, out checkPersonArgs dto, out string error)
		{
			error = null;
			checkPersonArgs checkPersonArgs2 = new checkPersonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkPersonArgs2;
			return true;
		}
	}

	public sealed class checkwantedArgs
	{
		public static bool TryParse(object[] wire, out checkwantedArgs dto, out string error)
		{
			error = null;
			checkwantedArgs checkwantedArgs2 = new checkwantedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkwantedArgs2;
			return true;
		}
	}

	public sealed class checkWantedListArgs
	{
		public static bool TryParse(object[] wire, out checkWantedListArgs dto, out string error)
		{
			error = null;
			checkWantedListArgs checkWantedListArgs2 = new checkWantedListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = checkWantedListArgs2;
			return true;
		}
	}

	public sealed class CHIP_IN_FACTORYArgs
	{
		public static bool TryParse(object[] wire, out CHIP_IN_FACTORYArgs dto, out string error)
		{
			error = null;
			CHIP_IN_FACTORYArgs cHIP_IN_FACTORYArgs = new CHIP_IN_FACTORYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_IN_FACTORYArgs;
			return true;
		}
	}

	public sealed class CHIP_MINIGAMEArgs
	{
		public static bool TryParse(object[] wire, out CHIP_MINIGAMEArgs dto, out string error)
		{
			error = null;
			CHIP_MINIGAMEArgs cHIP_MINIGAMEArgs = new CHIP_MINIGAMEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_MINIGAMEArgs;
			return true;
		}
	}

	public sealed class CHIP_MINIGAME_ATArgs
	{
		public static bool TryParse(object[] wire, out CHIP_MINIGAME_ATArgs dto, out string error)
		{
			error = null;
			CHIP_MINIGAME_ATArgs cHIP_MINIGAME_ATArgs = new CHIP_MINIGAME_ATArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_MINIGAME_ATArgs;
			return true;
		}
	}

	public sealed class CHIP_MINIGAME_CDArgs
	{
		public static bool TryParse(object[] wire, out CHIP_MINIGAME_CDArgs dto, out string error)
		{
			error = null;
			CHIP_MINIGAME_CDArgs cHIP_MINIGAME_CDArgs = new CHIP_MINIGAME_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_MINIGAME_CDArgs;
			return true;
		}
	}

	public sealed class CHIP_ON_WORKArgs
	{
		public static bool TryParse(object[] wire, out CHIP_ON_WORKArgs dto, out string error)
		{
			error = null;
			CHIP_ON_WORKArgs cHIP_ON_WORKArgs = new CHIP_ON_WORKArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_ON_WORKArgs;
			return true;
		}
	}

	public sealed class CHIP_RESERVEDArgs
	{
		public static bool TryParse(object[] wire, out CHIP_RESERVEDArgs dto, out string error)
		{
			error = null;
			CHIP_RESERVEDArgs cHIP_RESERVEDArgs = new CHIP_RESERVEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_RESERVEDArgs;
			return true;
		}
	}

	public sealed class CHIP_SLOTArgs
	{
		public static bool TryParse(object[] wire, out CHIP_SLOTArgs dto, out string error)
		{
			error = null;
			CHIP_SLOTArgs cHIP_SLOTArgs = new CHIP_SLOTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_SLOTArgs;
			return true;
		}
	}

	public sealed class CHIP_TP_CDArgs
	{
		public static bool TryParse(object[] wire, out CHIP_TP_CDArgs dto, out string error)
		{
			error = null;
			CHIP_TP_CDArgs cHIP_TP_CDArgs = new CHIP_TP_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_TP_CDArgs;
			return true;
		}
	}

	public sealed class CHIP_ZONE_EJECT_CDArgs
	{
		public static bool TryParse(object[] wire, out CHIP_ZONE_EJECT_CDArgs dto, out string error)
		{
			error = null;
			CHIP_ZONE_EJECT_CDArgs cHIP_ZONE_EJECT_CDArgs = new CHIP_ZONE_EJECT_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cHIP_ZONE_EJECT_CDArgs;
			return true;
		}
	}

	public sealed class chiprepair_cancelArgs
	{
		public static bool TryParse(object[] wire, out chiprepair_cancelArgs dto, out string error)
		{
			error = null;
			chiprepair_cancelArgs chiprepair_cancelArgs2 = new chiprepair_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = chiprepair_cancelArgs2;
			return true;
		}
	}

	public sealed class chiprepair_finishArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out chiprepair_finishArgs dto, out string error)
		{
			error = null;
			chiprepair_finishArgs chiprepair_finishArgs2 = new chiprepair_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			chiprepair_finishArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			chiprepair_finishArgs2.A1 = value2;
			dto = chiprepair_finishArgs2;
			return true;
		}
	}

	public sealed class clearArgs
	{
		public static bool TryParse(object[] wire, out clearArgs dto, out string error)
		{
			error = null;
			clearArgs clearArgs2 = new clearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = clearArgs2;
			return true;
		}
	}

	public sealed class clearCarryngArgs
	{
		public static bool TryParse(object[] wire, out clearCarryngArgs dto, out string error)
		{
			error = null;
			clearCarryngArgs clearCarryngArgs2 = new clearCarryngArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = clearCarryngArgs2;
			return true;
		}
	}

	public sealed class clearpropbyintArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out clearpropbyintArgs dto, out string error)
		{
			error = null;
			clearpropbyintArgs clearpropbyintArgs2 = new clearpropbyintArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			clearpropbyintArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			clearpropbyintArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = clearpropbyintArgs2;
			return true;
		}
	}

	public sealed class clearreportsArgs
	{
		public static bool TryParse(object[] wire, out clearreportsArgs dto, out string error)
		{
			error = null;
			clearreportsArgs clearreportsArgs2 = new clearreportsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = clearreportsArgs2;
			return true;
		}
	}

	public sealed class cleartainikiArgs
	{
		public static bool TryParse(object[] wire, out cleartainikiArgs dto, out string error)
		{
			error = null;
			cleartainikiArgs cleartainikiArgs2 = new cleartainikiArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cleartainikiArgs2;
			return true;
		}
	}

	public sealed class cleartrafficArgs
	{
		public static bool TryParse(object[] wire, out cleartrafficArgs dto, out string error)
		{
			error = null;
			cleartrafficArgs cleartrafficArgs2 = new cleartrafficArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cleartrafficArgs2;
			return true;
		}
	}

	public sealed class clearWantedLvlArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out clearWantedLvlArgs dto, out string error)
		{
			error = null;
			clearWantedLvlArgs clearWantedLvlArgs2 = new clearWantedLvlArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			clearWantedLvlArgs2.A0 = value;
			dto = clearWantedLvlArgs2;
			return true;
		}
	}

	public sealed class clickArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public int A6 { get; set; }

		public int A7 { get; set; }

		public int A8 { get; set; }

		public object A9 { get; set; }

		public static bool TryParse(object[] wire, out clickArgs dto, out string error)
		{
			error = null;
			clickArgs clickArgs2 = new clickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 10)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			clickArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			clickArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			clickArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			clickArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			clickArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			clickArgs2.A5 = value6;
			if (!TryInt(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			clickArgs2.A6 = value7;
			if (!TryInt(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			clickArgs2.A7 = value8;
			if (!TryInt(wire, 8, out var value9))
			{
				error = "a8";
				dto = null;
				return false;
			}
			clickArgs2.A8 = value9;
			clickArgs2.A9 = ((wire.Length > 9) ? wire[9] : null);
			dto = clickArgs2;
			return true;
		}
	}

	public sealed class Client_CarryPlayerArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out Client_CarryPlayerArgs dto, out string error)
		{
			error = null;
			Client_CarryPlayerArgs client_CarryPlayerArgs = new Client_CarryPlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_CarryPlayerArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_CarryPlayerArgs.A1 = ((wire.Length > 1) ? wire[1] : null);
			client_CarryPlayerArgs.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = client_CarryPlayerArgs;
			return true;
		}
	}

	public sealed class client_trycatchArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out client_trycatchArgs dto, out string error)
		{
			error = null;
			client_trycatchArgs client_trycatchArgs2 = new client_trycatchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			client_trycatchArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			client_trycatchArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			client_trycatchArgs2.A2 = value3;
			dto = client_trycatchArgs2;
			return true;
		}
	}

	public sealed class client_donate_buyCarArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_donate_buyCarArgs dto, out string error)
		{
			error = null;
			client_donate_buyCarArgs client_donate_buyCarArgs2 = new client_donate_buyCarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_donate_buyCarArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_donate_buyCarArgs2;
			return true;
		}
	}

	public sealed class client_donate_buyRubArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_donate_buyRubArgs dto, out string error)
		{
			error = null;
			client_donate_buyRubArgs client_donate_buyRubArgs2 = new client_donate_buyRubArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_donate_buyRubArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_donate_buyRubArgs2;
			return true;
		}
	}

	public sealed class client_donate_buySpecialCarArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_donate_buySpecialCarArgs dto, out string error)
		{
			error = null;
			client_donate_buySpecialCarArgs client_donate_buySpecialCarArgs2 = new client_donate_buySpecialCarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_donate_buySpecialCarArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_donate_buySpecialCarArgs2;
			return true;
		}
	}

	public sealed class client_AuthInitArgs
	{
		public static bool TryParse(object[] wire, out client_AuthInitArgs dto, out string error)
		{
			error = null;
			client_AuthInitArgs client_AuthInitArgs2 = new client_AuthInitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_AuthInitArgs2;
			return true;
		}
	}

	public sealed class client_binderArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out client_binderArgs dto, out string error)
		{
			error = null;
			client_binderArgs client_binderArgs2 = new client_binderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_binderArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_binderArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = client_binderArgs2;
			return true;
		}
	}

	public sealed class client_device_fpArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_device_fpArgs dto, out string error)
		{
			error = null;
			client_device_fpArgs client_device_fpArgs2 = new client_device_fpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_device_fpArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_device_fpArgs2;
			return true;
		}
	}

	public sealed class client_device_storeArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_device_storeArgs dto, out string error)
		{
			error = null;
			client_device_storeArgs client_device_storeArgs2 = new client_device_storeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_device_storeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_device_storeArgs2;
			return true;
		}
	}

	public sealed class client_dobivArgs
	{
		public static bool TryParse(object[] wire, out client_dobivArgs dto, out string error)
		{
			error = null;
			client_dobivArgs client_dobivArgs2 = new client_dobivArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_dobivArgs2;
			return true;
		}
	}

	public sealed class client_ensureDeathPopupArgs
	{
		public static bool TryParse(object[] wire, out client_ensureDeathPopupArgs dto, out string error)
		{
			error = null;
			client_ensureDeathPopupArgs client_ensureDeathPopupArgs2 = new client_ensureDeathPopupArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_ensureDeathPopupArgs2;
			return true;
		}
	}

	public sealed class Client_LockBreak_CanceledArgs
	{
		public static bool TryParse(object[] wire, out Client_LockBreak_CanceledArgs dto, out string error)
		{
			error = null;
			Client_LockBreak_CanceledArgs client_LockBreak_CanceledArgs = new Client_LockBreak_CanceledArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_LockBreak_CanceledArgs;
			return true;
		}
	}

	public sealed class Client_LockBreak_CreateLockpickArgs
	{
		public static bool TryParse(object[] wire, out Client_LockBreak_CreateLockpickArgs dto, out string error)
		{
			error = null;
			Client_LockBreak_CreateLockpickArgs client_LockBreak_CreateLockpickArgs = new Client_LockBreak_CreateLockpickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_LockBreak_CreateLockpickArgs;
			return true;
		}
	}

	public sealed class Client_LockBreak_KeyholeLockOpenedArgs
	{
		public static bool TryParse(object[] wire, out Client_LockBreak_KeyholeLockOpenedArgs dto, out string error)
		{
			error = null;
			Client_LockBreak_KeyholeLockOpenedArgs client_LockBreak_KeyholeLockOpenedArgs = new Client_LockBreak_KeyholeLockOpenedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_LockBreak_KeyholeLockOpenedArgs;
			return true;
		}
	}

	public sealed class Client_LockBreak_LockpickBrokenArgs
	{
		public static bool TryParse(object[] wire, out Client_LockBreak_LockpickBrokenArgs dto, out string error)
		{
			error = null;
			Client_LockBreak_LockpickBrokenArgs client_LockBreak_LockpickBrokenArgs = new Client_LockBreak_LockpickBrokenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_LockBreak_LockpickBrokenArgs;
			return true;
		}
	}

	public sealed class client_OnBrowserInitArgs
	{
		public static bool TryParse(object[] wire, out client_OnBrowserInitArgs dto, out string error)
		{
			error = null;
			client_OnBrowserInitArgs client_OnBrowserInitArgs2 = new client_OnBrowserInitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_OnBrowserInitArgs2;
			return true;
		}
	}

	public sealed class client_OnCefInputChangedArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_OnCefInputChangedArgs dto, out string error)
		{
			error = null;
			client_OnCefInputChangedArgs client_OnCefInputChangedArgs2 = new client_OnCefInputChangedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnCefInputChangedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_OnCefInputChangedArgs2;
			return true;
		}
	}

	public sealed class client_OnChatInputChangedArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_OnChatInputChangedArgs dto, out string error)
		{
			error = null;
			client_OnChatInputChangedArgs client_OnChatInputChangedArgs2 = new client_OnChatInputChangedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnChatInputChangedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_OnChatInputChangedArgs2;
			return true;
		}
	}

	public sealed class client_OnDialogCallbackArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_OnDialogCallbackArgs dto, out string error)
		{
			error = null;
			client_OnDialogCallbackArgs client_OnDialogCallbackArgs2 = new client_OnDialogCallbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnDialogCallbackArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_OnDialogCallbackArgs2;
			return true;
		}
	}

	public sealed class client_OnHospitalDialogCallbackArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out client_OnHospitalDialogCallbackArgs dto, out string error)
		{
			error = null;
			client_OnHospitalDialogCallbackArgs client_OnHospitalDialogCallbackArgs2 = new client_OnHospitalDialogCallbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			client_OnHospitalDialogCallbackArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			client_OnHospitalDialogCallbackArgs2.A1 = value2;
			dto = client_OnHospitalDialogCallbackArgs2;
			return true;
		}
	}

	public sealed class client_OnSelectCharacterv2Args
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out client_OnSelectCharacterv2Args dto, out string error)
		{
			error = null;
			client_OnSelectCharacterv2Args client_OnSelectCharacterv2Args2 = new client_OnSelectCharacterv2Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnSelectCharacterv2Args2.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_OnSelectCharacterv2Args2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = client_OnSelectCharacterv2Args2;
			return true;
		}
	}

	public sealed class client_OnSignInTotpArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_OnSignInTotpArgs dto, out string error)
		{
			error = null;
			client_OnSignInTotpArgs client_OnSignInTotpArgs2 = new client_OnSignInTotpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnSignInTotpArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_OnSignInTotpArgs2;
			return true;
		}
	}

	public sealed class client_OnSignInv2Args
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out client_OnSignInv2Args dto, out string error)
		{
			error = null;
			client_OnSignInv2Args client_OnSignInv2Args2 = new client_OnSignInv2Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnSignInv2Args2.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_OnSignInv2Args2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = client_OnSignInv2Args2;
			return true;
		}
	}

	public sealed class client_OnSignUpv2Args
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public object A4 { get; set; }

		public static bool TryParse(object[] wire, out client_OnSignUpv2Args dto, out string error)
		{
			error = null;
			client_OnSignUpv2Args client_OnSignUpv2Args2 = new client_OnSignUpv2Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_OnSignUpv2Args2.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_OnSignUpv2Args2.A1 = ((wire.Length > 1) ? wire[1] : null);
			client_OnSignUpv2Args2.A2 = ((wire.Length > 2) ? wire[2] : null);
			client_OnSignUpv2Args2.A3 = ((wire.Length > 3) ? wire[3] : null);
			client_OnSignUpv2Args2.A4 = ((wire.Length > 4) ? wire[4] : null);
			dto = client_OnSignUpv2Args2;
			return true;
		}
	}

	public sealed class client_pcMenuExitArgs
	{
		public static bool TryParse(object[] wire, out client_pcMenuExitArgs dto, out string error)
		{
			error = null;
			client_pcMenuExitArgs client_pcMenuExitArgs2 = new client_pcMenuExitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_pcMenuExitArgs2;
			return true;
		}
	}

	public sealed class client_pcMenuInputArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out client_pcMenuInputArgs dto, out string error)
		{
			error = null;
			client_pcMenuInputArgs client_pcMenuInputArgs2 = new client_pcMenuInputArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_pcMenuInputArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			client_pcMenuInputArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = client_pcMenuInputArgs2;
			return true;
		}
	}

	public sealed class client_spawnSelector_tryOpenArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out client_spawnSelector_tryOpenArgs dto, out string error)
		{
			error = null;
			client_spawnSelector_tryOpenArgs client_spawnSelector_tryOpenArgs2 = new client_spawnSelector_tryOpenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			client_spawnSelector_tryOpenArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = client_spawnSelector_tryOpenArgs2;
			return true;
		}
	}

	public sealed class client_wantedListRequestArgs
	{
		public static bool TryParse(object[] wire, out client_wantedListRequestArgs dto, out string error)
		{
			error = null;
			client_wantedListRequestArgs client_wantedListRequestArgs2 = new client_wantedListRequestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = client_wantedListRequestArgs2;
			return true;
		}
	}

	public sealed class closeAutoArgs
	{
		public static bool TryParse(object[] wire, out closeAutoArgs dto, out string error)
		{
			error = null;
			closeAutoArgs closeAutoArgs2 = new closeAutoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = closeAutoArgs2;
			return true;
		}
	}

	public sealed class closereportArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out closereportArgs dto, out string error)
		{
			error = null;
			closereportArgs closereportArgs2 = new closereportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			closereportArgs2.A0 = value;
			dto = closereportArgs2;
			return true;
		}
	}

	public sealed class closeStockArgs
	{
		public static bool TryParse(object[] wire, out closeStockArgs dto, out string error)
		{
			error = null;
			closeStockArgs closeStockArgs2 = new closeStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = closeStockArgs2;
			return true;
		}
	}

	public sealed class closeWalkieTalkieMenuArgs
	{
		public static bool TryParse(object[] wire, out closeWalkieTalkieMenuArgs dto, out string error)
		{
			error = null;
			closeWalkieTalkieMenuArgs closeWalkieTalkieMenuArgs2 = new closeWalkieTalkieMenuArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = closeWalkieTalkieMenuArgs2;
			return true;
		}
	}

	public sealed class clothesArgs
	{
		public static bool TryParse(object[] wire, out clothesArgs dto, out string error)
		{
			error = null;
			clothesArgs clothesArgs2 = new clothesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = clothesArgs2;
			return true;
		}
	}

	public sealed class cloud_sound_jobs_shaxta_kirka2_oggArgs
	{
		public static bool TryParse(object[] wire, out cloud_sound_jobs_shaxta_kirka2_oggArgs dto, out string error)
		{
			error = null;
			cloud_sound_jobs_shaxta_kirka2_oggArgs cloud_sound_jobs_shaxta_kirka2_oggArgs2 = new cloud_sound_jobs_shaxta_kirka2_oggArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cloud_sound_jobs_shaxta_kirka2_oggArgs2;
			return true;
		}
	}

	public sealed class cloud_sound_minigames_radar_ckick_oggArgs
	{
		public static bool TryParse(object[] wire, out cloud_sound_minigames_radar_ckick_oggArgs dto, out string error)
		{
			error = null;
			cloud_sound_minigames_radar_ckick_oggArgs cloud_sound_minigames_radar_ckick_oggArgs2 = new cloud_sound_minigames_radar_ckick_oggArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cloud_sound_minigames_radar_ckick_oggArgs2;
			return true;
		}
	}

	public sealed class cloud_sound_minigames_toilet_finish_mp3Args
	{
		public static bool TryParse(object[] wire, out cloud_sound_minigames_toilet_finish_mp3Args dto, out string error)
		{
			error = null;
			cloud_sound_minigames_toilet_finish_mp3Args cloud_sound_minigames_toilet_finish_mp3Args2 = new cloud_sound_minigames_toilet_finish_mp3Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cloud_sound_minigames_toilet_finish_mp3Args2;
			return true;
		}
	}

	public sealed class COLLECTOR_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out COLLECTOR_RENT_PEDArgs dto, out string error)
		{
			error = null;
			COLLECTOR_RENT_PEDArgs cOLLECTOR_RENT_PEDArgs = new COLLECTOR_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cOLLECTOR_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class connecttypeArgs
	{
		public static bool TryParse(object[] wire, out connecttypeArgs dto, out string error)
		{
			error = null;
			connecttypeArgs connecttypeArgs2 = new connecttypeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = connecttypeArgs2;
			return true;
		}
	}

	public sealed class contArgs
	{
		public static bool TryParse(object[] wire, out contArgs dto, out string error)
		{
			error = null;
			contArgs contArgs2 = new contArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = contArgs2;
			return true;
		}
	}

	public sealed class crclearArgs
	{
		public static bool TryParse(object[] wire, out crclearArgs dto, out string error)
		{
			error = null;
			crclearArgs crclearArgs2 = new crclearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = crclearArgs2;
			return true;
		}
	}

	public sealed class createbusinessArgs
	{
		public static bool TryParse(object[] wire, out createbusinessArgs dto, out string error)
		{
			error = null;
			createbusinessArgs createbusinessArgs2 = new createbusinessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createbusinessArgs2;
			return true;
		}
	}

	public sealed class createbusinessinfoArgs
	{
		public static bool TryParse(object[] wire, out createbusinessinfoArgs dto, out string error)
		{
			error = null;
			createbusinessinfoArgs createbusinessinfoArgs2 = new createbusinessinfoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createbusinessinfoArgs2;
			return true;
		}
	}

	public sealed class createCacheSpriteArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out createCacheSpriteArgs dto, out string error)
		{
			error = null;
			createCacheSpriteArgs createCacheSpriteArgs2 = new createCacheSpriteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			createCacheSpriteArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			createCacheSpriteArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			createCacheSpriteArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = createCacheSpriteArgs2;
			return true;
		}
	}

	public sealed class CreateCharacterArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public bool A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public float A6 { get; set; }

		public float A7 { get; set; }

		public string A8 { get; set; }

		public string A9 { get; set; }

		public string A10 { get; set; }

		public string A11 { get; set; }

		public static bool TryParse(object[] wire, out CreateCharacterArgs dto, out string error)
		{
			error = null;
			CreateCharacterArgs createCharacterArgs = new CreateCharacterArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 12)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			createCharacterArgs.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			createCharacterArgs.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			createCharacterArgs.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			createCharacterArgs.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			createCharacterArgs.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			createCharacterArgs.A5 = value6;
			if (!TryFloat(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			createCharacterArgs.A6 = value7;
			if (!TryFloat(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			createCharacterArgs.A7 = value8;
			if (!TryString(wire, 8, out var value9))
			{
				error = "a8";
				dto = null;
				return false;
			}
			createCharacterArgs.A8 = value9;
			if (!TryString(wire, 9, out var value10))
			{
				error = "a9";
				dto = null;
				return false;
			}
			createCharacterArgs.A9 = value10;
			if (!TryString(wire, 10, out var value11))
			{
				error = "a10";
				dto = null;
				return false;
			}
			createCharacterArgs.A10 = value11;
			if (!TryString(wire, 11, out var value12))
			{
				error = "a11";
				dto = null;
				return false;
			}
			createCharacterArgs.A11 = value12;
			dto = createCharacterArgs;
			return true;
		}
	}

	public sealed class creategarageArgs
	{
		public static bool TryParse(object[] wire, out creategarageArgs dto, out string error)
		{
			error = null;
			creategarageArgs creategarageArgs2 = new creategarageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = creategarageArgs2;
			return true;
		}
	}

	public sealed class createhouseArgs
	{
		public static bool TryParse(object[] wire, out createhouseArgs dto, out string error)
		{
			error = null;
			createhouseArgs createhouseArgs2 = new createhouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createhouseArgs2;
			return true;
		}
	}

	public sealed class createlootArgs
	{
		public static bool TryParse(object[] wire, out createlootArgs dto, out string error)
		{
			error = null;
			createlootArgs createlootArgs2 = new createlootArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createlootArgs2;
			return true;
		}
	}

	public sealed class creatempArgs
	{
		public static bool TryParse(object[] wire, out creatempArgs dto, out string error)
		{
			error = null;
			creatempArgs creatempArgs2 = new creatempArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = creatempArgs2;
			return true;
		}
	}

	public sealed class createsafeArgs
	{
		public static bool TryParse(object[] wire, out createsafeArgs dto, out string error)
		{
			error = null;
			createsafeArgs createsafeArgs2 = new createsafeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createsafeArgs2;
			return true;
		}
	}

	public sealed class createunloadpointArgs
	{
		public static bool TryParse(object[] wire, out createunloadpointArgs dto, out string error)
		{
			error = null;
			createunloadpointArgs createunloadpointArgs2 = new createunloadpointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = createunloadpointArgs2;
			return true;
		}
	}

	public sealed class crimebanArgs
	{
		public static bool TryParse(object[] wire, out crimebanArgs dto, out string error)
		{
			error = null;
			crimebanArgs crimebanArgs2 = new crimebanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = crimebanArgs2;
			return true;
		}
	}

	public sealed class cuffUpdateArgs
	{
		public static bool TryParse(object[] wire, out cuffUpdateArgs dto, out string error)
		{
			error = null;
			cuffUpdateArgs cuffUpdateArgs2 = new cuffUpdateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cuffUpdateArgs2;
			return true;
		}
	}

	public sealed class cutsceneEndedArgs
	{
		public static bool TryParse(object[] wire, out cutsceneEndedArgs dto, out string error)
		{
			error = null;
			cutsceneEndedArgs cutsceneEndedArgs2 = new cutsceneEndedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = cutsceneEndedArgs2;
			return true;
		}
	}

	public sealed class debugRenderArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out debugRenderArgs dto, out string error)
		{
			error = null;
			debugRenderArgs debugRenderArgs2 = new debugRenderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			debugRenderArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = debugRenderArgs2;
			return true;
		}
	}

	public sealed class defaultadminaccessArgs
	{
		public static bool TryParse(object[] wire, out defaultadminaccessArgs dto, out string error)
		{
			error = null;
			defaultadminaccessArgs defaultadminaccessArgs2 = new defaultadminaccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = defaultadminaccessArgs2;
			return true;
		}
	}

	public sealed class defender_forfeitArgs
	{
		public static bool TryParse(object[] wire, out defender_forfeitArgs dto, out string error)
		{
			error = null;
			defender_forfeitArgs defender_forfeitArgs2 = new defender_forfeitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = defender_forfeitArgs2;
			return true;
		}
	}

	public sealed class defender_no_showArgs
	{
		public static bool TryParse(object[] wire, out defender_no_showArgs dto, out string error)
		{
			error = null;
			defender_no_showArgs defender_no_showArgs2 = new defender_no_showArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = defender_no_showArgs2;
			return true;
		}
	}

	public sealed class deladArgs
	{
		public static bool TryParse(object[] wire, out deladArgs dto, out string error)
		{
			error = null;
			deladArgs deladArgs2 = new deladArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deladArgs2;
			return true;
		}
	}

	public sealed class deladminArgs
	{
		public static bool TryParse(object[] wire, out deladminArgs dto, out string error)
		{
			error = null;
			deladminArgs deladminArgs2 = new deladminArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deladminArgs2;
			return true;
		}
	}

	public sealed class delbliporgArgs
	{
		public static bool TryParse(object[] wire, out delbliporgArgs dto, out string error)
		{
			error = null;
			delbliporgArgs delbliporgArgs2 = new delbliporgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delbliporgArgs2;
			return true;
		}
	}

	public sealed class deletearmorArgs
	{
		public static bool TryParse(object[] wire, out deletearmorArgs dto, out string error)
		{
			error = null;
			deletearmorArgs deletearmorArgs2 = new deletearmorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deletearmorArgs2;
			return true;
		}
	}

	public sealed class deletebusinessArgs
	{
		public static bool TryParse(object[] wire, out deletebusinessArgs dto, out string error)
		{
			error = null;
			deletebusinessArgs deletebusinessArgs2 = new deletebusinessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deletebusinessArgs2;
			return true;
		}
	}

	public sealed class deleteproductsArgs
	{
		public static bool TryParse(object[] wire, out deleteproductsArgs dto, out string error)
		{
			error = null;
			deleteproductsArgs deleteproductsArgs2 = new deleteproductsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deleteproductsArgs2;
			return true;
		}
	}

	public sealed class delfamilyArgs
	{
		public static bool TryParse(object[] wire, out delfamilyArgs dto, out string error)
		{
			error = null;
			delfamilyArgs delfamilyArgs2 = new delfamilyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delfamilyArgs2;
			return true;
		}
	}

	public sealed class delfracArgs
	{
		public static bool TryParse(object[] wire, out delfracArgs dto, out string error)
		{
			error = null;
			delfracArgs delfracArgs2 = new delfracArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delfracArgs2;
			return true;
		}
	}

	public sealed class delgunArgs
	{
		public static bool TryParse(object[] wire, out delgunArgs dto, out string error)
		{
			error = null;
			delgunArgs delgunArgs2 = new delgunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delgunArgs2;
			return true;
		}
	}

	public sealed class delhouseownerArgs
	{
		public static bool TryParse(object[] wire, out delhouseownerArgs dto, out string error)
		{
			error = null;
			delhouseownerArgs delhouseownerArgs2 = new delhouseownerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delhouseownerArgs2;
			return true;
		}
	}

	public sealed class deljobArgs
	{
		public static bool TryParse(object[] wire, out deljobArgs dto, out string error)
		{
			error = null;
			deljobArgs deljobArgs2 = new deljobArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = deljobArgs2;
			return true;
		}
	}

	public sealed class delleaderArgs
	{
		public static bool TryParse(object[] wire, out delleaderArgs dto, out string error)
		{
			error = null;
			delleaderArgs delleaderArgs2 = new delleaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delleaderArgs2;
			return true;
		}
	}

	public sealed class delmilitaryticketArgs
	{
		public static bool TryParse(object[] wire, out delmilitaryticketArgs dto, out string error)
		{
			error = null;
			delmilitaryticketArgs delmilitaryticketArgs2 = new delmilitaryticketArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delmilitaryticketArgs2;
			return true;
		}
	}

	public sealed class delmyvehArgs
	{
		public static bool TryParse(object[] wire, out delmyvehArgs dto, out string error)
		{
			error = null;
			delmyvehArgs delmyvehArgs2 = new delmyvehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delmyvehArgs2;
			return true;
		}
	}

	public sealed class delobjArgs
	{
		public static bool TryParse(object[] wire, out delobjArgs dto, out string error)
		{
			error = null;
			delobjArgs delobjArgs2 = new delobjArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delobjArgs2;
			return true;
		}
	}

	public sealed class delobjectsArgs
	{
		public static bool TryParse(object[] wire, out delobjectsArgs dto, out string error)
		{
			error = null;
			delobjectsArgs delobjectsArgs2 = new delobjectsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delobjectsArgs2;
			return true;
		}
	}

	public sealed class delvehArgs
	{
		public static bool TryParse(object[] wire, out delvehArgs dto, out string error)
		{
			error = null;
			delvehArgs delvehArgs2 = new delvehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delvehArgs2;
			return true;
		}
	}

	public sealed class delvehallArgs
	{
		public static bool TryParse(object[] wire, out delvehallArgs dto, out string error)
		{
			error = null;
			delvehallArgs delvehallArgs2 = new delvehallArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delvehallArgs2;
			return true;
		}
	}

	public sealed class delvehidArgs
	{
		public static bool TryParse(object[] wire, out delvehidArgs dto, out string error)
		{
			error = null;
			delvehidArgs delvehidArgs2 = new delvehidArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delvehidArgs2;
			return true;
		}
	}

	public sealed class delWheelCamArgs
	{
		public static bool TryParse(object[] wire, out delWheelCamArgs dto, out string error)
		{
			error = null;
			delWheelCamArgs delWheelCamArgs2 = new delWheelCamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = delWheelCamArgs2;
			return true;
		}
	}

	public sealed class Demorgan_EndMinigameArgs
	{
		public static bool TryParse(object[] wire, out Demorgan_EndMinigameArgs dto, out string error)
		{
			error = null;
			Demorgan_EndMinigameArgs demorgan_EndMinigameArgs = new Demorgan_EndMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = demorgan_EndMinigameArgs;
			return true;
		}
	}

	public sealed class Demorgan_EndMinigameYArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out Demorgan_EndMinigameYArgs dto, out string error)
		{
			error = null;
			Demorgan_EndMinigameYArgs demorgan_EndMinigameYArgs = new Demorgan_EndMinigameYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			demorgan_EndMinigameYArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = demorgan_EndMinigameYArgs;
			return true;
		}
	}

	public sealed class Demorgan_FailMinigameArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out Demorgan_FailMinigameArgs dto, out string error)
		{
			error = null;
			Demorgan_FailMinigameArgs demorgan_FailMinigameArgs = new Demorgan_FailMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			demorgan_FailMinigameArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = demorgan_FailMinigameArgs;
			return true;
		}
	}

	public sealed class Demorgan_isMinigameArgs
	{
		public static bool TryParse(object[] wire, out Demorgan_isMinigameArgs dto, out string error)
		{
			error = null;
			Demorgan_isMinigameArgs demorgan_isMinigameArgs = new Demorgan_isMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = demorgan_isMinigameArgs;
			return true;
		}
	}

	public sealed class Demorgan_NoEndArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out Demorgan_NoEndArgs dto, out string error)
		{
			error = null;
			Demorgan_NoEndArgs demorgan_NoEndArgs = new Demorgan_NoEndArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			demorgan_NoEndArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = demorgan_NoEndArgs;
			return true;
		}
	}

	public sealed class Demorgan_WorkIndexArgs
	{
		public static bool TryParse(object[] wire, out Demorgan_WorkIndexArgs dto, out string error)
		{
			error = null;
			Demorgan_WorkIndexArgs demorgan_WorkIndexArgs = new Demorgan_WorkIndexArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = demorgan_WorkIndexArgs;
			return true;
		}
	}

	public sealed class devicesArgs
	{
		public static bool TryParse(object[] wire, out devicesArgs dto, out string error)
		{
			error = null;
			devicesArgs devicesArgs2 = new devicesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = devicesArgs2;
			return true;
		}
	}

	public sealed class dialogCallbackArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out dialogCallbackArgs dto, out string error)
		{
			error = null;
			dialogCallbackArgs dialogCallbackArgs2 = new dialogCallbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dialogCallbackArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dialogCallbackArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = dialogCallbackArgs2;
			return true;
		}
	}

	public sealed class dialPressArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out dialPressArgs dto, out string error)
		{
			error = null;
			dialPressArgs dialPressArgs2 = new dialPressArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			dialPressArgs2.A0 = value;
			dto = dialPressArgs2;
			return true;
		}
	}

	public sealed class dimakrutArgs
	{
		public static bool TryParse(object[] wire, out dimakrutArgs dto, out string error)
		{
			error = null;
			dimakrutArgs dimakrutArgs2 = new dimakrutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = dimakrutArgs2;
			return true;
		}
	}

	public sealed class disabledmgArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out disabledmgArgs dto, out string error)
		{
			error = null;
			disabledmgArgs disabledmgArgs2 = new disabledmgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			disabledmgArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			disabledmgArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = disabledmgArgs2;
			return true;
		}
	}

	public sealed class disableRadioArgs
	{
		public static bool TryParse(object[] wire, out disableRadioArgs dto, out string error)
		{
			error = null;
			disableRadioArgs disableRadioArgs2 = new disableRadioArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = disableRadioArgs2;
			return true;
		}
	}

	public sealed class discord_gg_trace_rpArgs
	{
		public static bool TryParse(object[] wire, out discord_gg_trace_rpArgs dto, out string error)
		{
			error = null;
			discord_gg_trace_rpArgs discord_gg_trace_rpArgs2 = new discord_gg_trace_rpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = discord_gg_trace_rpArgs2;
			return true;
		}
	}

	public sealed class dismissInputArgs
	{
		public static bool TryParse(object[] wire, out dismissInputArgs dto, out string error)
		{
			error = null;
			dismissInputArgs dismissInputArgs2 = new dismissInputArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = dismissInputArgs2;
			return true;
		}
	}

	public sealed class dochideArgs
	{
		public static bool TryParse(object[] wire, out dochideArgs dto, out string error)
		{
			error = null;
			dochideArgs dochideArgs2 = new dochideArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = dochideArgs2;
			return true;
		}
	}

	public sealed class doneCutsceneArgs
	{
		public static bool TryParse(object[] wire, out doneCutsceneArgs dto, out string error)
		{
			error = null;
			doneCutsceneArgs doneCutsceneArgs2 = new doneCutsceneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = doneCutsceneArgs2;
			return true;
		}
	}

	public sealed class droneArgs
	{
		public static bool TryParse(object[] wire, out droneArgs dto, out string error)
		{
			error = null;
			droneArgs droneArgs2 = new droneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = droneArgs2;
			return true;
		}
	}

	public sealed class dronejammerArgs
	{
		public static bool TryParse(object[] wire, out dronejammerArgs dto, out string error)
		{
			error = null;
			dronejammerArgs dronejammerArgs2 = new dronejammerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = dronejammerArgs2;
			return true;
		}
	}

	public sealed class drugaddictionArgs
	{
		public static bool TryParse(object[] wire, out drugaddictionArgs dto, out string error)
		{
			error = null;
			drugaddictionArgs drugaddictionArgs2 = new drugaddictionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = drugaddictionArgs2;
			return true;
		}
	}

	public sealed class drugattackArgs
	{
		public static bool TryParse(object[] wire, out drugattackArgs dto, out string error)
		{
			error = null;
			drugattackArgs drugattackArgs2 = new drugattackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = drugattackArgs2;
			return true;
		}
	}

	public sealed class drugcureArgs
	{
		public static bool TryParse(object[] wire, out drugcureArgs dto, out string error)
		{
			error = null;
			drugcureArgs drugcureArgs2 = new drugcureArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = drugcureArgs2;
			return true;
		}
	}

	public sealed class drugwithdrawArgs
	{
		public static bool TryParse(object[] wire, out drugwithdrawArgs dto, out string error)
		{
			error = null;
			drugwithdrawArgs drugwithdrawArgs2 = new drugwithdrawArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = drugwithdrawArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_buy_animationArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_animations_buy_animationArgs dto, out string error)
		{
			error = null;
			e_dev_animations_buy_animationArgs e_dev_animations_buy_animationArgs2 = new e_dev_animations_buy_animationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_animations_buy_animationArgs2.A0 = value;
			dto = e_dev_animations_buy_animationArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_paired_requestArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_animations_paired_requestArgs dto, out string error)
		{
			error = null;
			e_dev_animations_paired_requestArgs e_dev_animations_paired_requestArgs2 = new e_dev_animations_paired_requestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_animations_paired_requestArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_animations_paired_requestArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_play_animationArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_animations_play_animationArgs dto, out string error)
		{
			error = null;
			e_dev_animations_play_animationArgs e_dev_animations_play_animationArgs2 = new e_dev_animations_play_animationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_animations_play_animationArgs2.A0 = value;
			dto = e_dev_animations_play_animationArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_request_syncArgs
	{
		public static bool TryParse(object[] wire, out e_dev_animations_request_syncArgs dto, out string error)
		{
			error = null;
			e_dev_animations_request_syncArgs e_dev_animations_request_syncArgs2 = new e_dev_animations_request_syncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_animations_request_syncArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_set_favouriteArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_animations_set_favouriteArgs dto, out string error)
		{
			error = null;
			e_dev_animations_set_favouriteArgs e_dev_animations_set_favouriteArgs2 = new e_dev_animations_set_favouriteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_animations_set_favouriteArgs2.A0 = value;
			dto = e_dev_animations_set_favouriteArgs2;
			return true;
		}
	}

	public sealed class e_dev_animations_stop_animationArgs
	{
		public static bool TryParse(object[] wire, out e_dev_animations_stop_animationArgs dto, out string error)
		{
			error = null;
			e_dev_animations_stop_animationArgs e_dev_animations_stop_animationArgs2 = new e_dev_animations_stop_animationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_animations_stop_animationArgs2;
			return true;
		}
	}

	public sealed class e_dev_anticheat_weaponResetArgs
	{
		public static bool TryParse(object[] wire, out e_dev_anticheat_weaponResetArgs dto, out string error)
		{
			error = null;
			e_dev_anticheat_weaponResetArgs e_dev_anticheat_weaponResetArgs2 = new e_dev_anticheat_weaponResetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_anticheat_weaponResetArgs2;
			return true;
		}
	}

	public sealed class e_dev_arrestMenu_cancelArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_arrestMenu_cancelArgs dto, out string error)
		{
			error = null;
			e_dev_arrestMenu_cancelArgs e_dev_arrestMenu_cancelArgs2 = new e_dev_arrestMenu_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_cancelArgs2.A0 = value;
			dto = e_dev_arrestMenu_cancelArgs2;
			return true;
		}
	}

	public sealed class e_dev_arrestMenu_global_escapeArgs
	{
		public static bool TryParse(object[] wire, out e_dev_arrestMenu_global_escapeArgs dto, out string error)
		{
			error = null;
			e_dev_arrestMenu_global_escapeArgs e_dev_arrestMenu_global_escapeArgs2 = new e_dev_arrestMenu_global_escapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_arrestMenu_global_escapeArgs2;
			return true;
		}
	}

	public sealed class e_dev_arrestMenu_submitArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public int A2 { get; set; }

		public string A3 { get; set; }

		public bool A4 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_arrestMenu_submitArgs dto, out string error)
		{
			error = null;
			e_dev_arrestMenu_submitArgs e_dev_arrestMenu_submitArgs2 = new e_dev_arrestMenu_submitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_submitArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_submitArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_submitArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_submitArgs2.A3 = value4;
			if (!TryBool(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			e_dev_arrestMenu_submitArgs2.A4 = value5;
			dto = e_dev_arrestMenu_submitArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_buyArgs
	{
		public static bool TryParse(object[] wire, out e_dev_chipTuning_buyArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_buyArgs e_dev_chipTuning_buyArgs2 = new e_dev_chipTuning_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_chipTuning_buyArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_buy_controllerArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_chipTuning_buy_controllerArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_buy_controllerArgs e_dev_chipTuning_buy_controllerArgs2 = new e_dev_chipTuning_buy_controllerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_chipTuning_buy_controllerArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_chipTuning_buy_controllerArgs2.A1 = value2;
			dto = e_dev_chipTuning_buy_controllerArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_buy_handlingArgs
	{
		public string A0 { get; set; }

		public double A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_chipTuning_buy_handlingArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_buy_handlingArgs e_dev_chipTuning_buy_handlingArgs2 = new e_dev_chipTuning_buy_handlingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_chipTuning_buy_handlingArgs2.A0 = value;
			if (!TryDouble(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_chipTuning_buy_handlingArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e_dev_chipTuning_buy_handlingArgs2.A2 = value3;
			dto = e_dev_chipTuning_buy_handlingArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_leaveArgs
	{
		public static bool TryParse(object[] wire, out e_dev_chipTuning_leaveArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_leaveArgs e_dev_chipTuning_leaveArgs2 = new e_dev_chipTuning_leaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_chipTuning_leaveArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_set_handlingArgs
	{
		public static bool TryParse(object[] wire, out e_dev_chipTuning_set_handlingArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_set_handlingArgs e_dev_chipTuning_set_handlingArgs2 = new e_dev_chipTuning_set_handlingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_chipTuning_set_handlingArgs2;
			return true;
		}
	}

	public sealed class e_dev_chipTuning_updateArgs
	{
		public static bool TryParse(object[] wire, out e_dev_chipTuning_updateArgs dto, out string error)
		{
			error = null;
			e_dev_chipTuning_updateArgs e_dev_chipTuning_updateArgs2 = new e_dev_chipTuning_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_chipTuning_updateArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_actionArgs
	{
		public static bool TryParse(object[] wire, out e_dev_creator_blips_actionArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_actionArgs e_dev_creator_blips_actionArgs2 = new e_dev_creator_blips_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_creator_blips_actionArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_change_positionArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_creator_blips_change_positionArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_change_positionArgs e_dev_creator_blips_change_positionArgs2 = new e_dev_creator_blips_change_positionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_creator_blips_change_positionArgs2.A0 = value;
			dto = e_dev_creator_blips_change_positionArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_createArgs
	{
		public static bool TryParse(object[] wire, out e_dev_creator_blips_createArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_createArgs e_dev_creator_blips_createArgs2 = new e_dev_creator_blips_createArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_creator_blips_createArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_deleteArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_creator_blips_deleteArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_deleteArgs e_dev_creator_blips_deleteArgs2 = new e_dev_creator_blips_deleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_creator_blips_deleteArgs2.A0 = value;
			dto = e_dev_creator_blips_deleteArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_requestArgs
	{
		public static bool TryParse(object[] wire, out e_dev_creator_blips_requestArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_requestArgs e_dev_creator_blips_requestArgs2 = new e_dev_creator_blips_requestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_creator_blips_requestArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_saveArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_creator_blips_saveArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_saveArgs e_dev_creator_blips_saveArgs2 = new e_dev_creator_blips_saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_creator_blips_saveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_creator_blips_saveArgs2.A1 = value2;
			dto = e_dev_creator_blips_saveArgs2;
			return true;
		}
	}

	public sealed class e_dev_creator_blips_teleport_to_blipArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_creator_blips_teleport_to_blipArgs dto, out string error)
		{
			error = null;
			e_dev_creator_blips_teleport_to_blipArgs e_dev_creator_blips_teleport_to_blipArgs2 = new e_dev_creator_blips_teleport_to_blipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_creator_blips_teleport_to_blipArgs2.A0 = value;
			dto = e_dev_creator_blips_teleport_to_blipArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_alert_marker_requestArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_alert_marker_requestArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_alert_marker_requestArgs e_dev_crew_system_alert_marker_requestArgs2 = new e_dev_crew_system_alert_marker_requestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_alert_marker_requestArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_crew_system_alert_marker_requestArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e_dev_crew_system_alert_marker_requestArgs2.A2 = value3;
			dto = e_dev_crew_system_alert_marker_requestArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_callServerArgs
	{
		public static bool TryParse(object[] wire, out e_dev_crew_system_callServerArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_callServerArgs e_dev_crew_system_callServerArgs2 = new e_dev_crew_system_callServerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_crew_system_callServerArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_change_invited_codeArgs
	{
		public static bool TryParse(object[] wire, out e_dev_crew_system_change_invited_codeArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_change_invited_codeArgs e_dev_crew_system_change_invited_codeArgs2 = new e_dev_crew_system_change_invited_codeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_crew_system_change_invited_codeArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_createArgs
	{
		public static bool TryParse(object[] wire, out e_dev_crew_system_createArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_createArgs e_dev_crew_system_createArgs2 = new e_dev_crew_system_createArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_crew_system_createArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_disbandmentArgs
	{
		public static bool TryParse(object[] wire, out e_dev_crew_system_disbandmentArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_disbandmentArgs e_dev_crew_system_disbandmentArgs2 = new e_dev_crew_system_disbandmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_crew_system_disbandmentArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_enter_codeArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_enter_codeArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_enter_codeArgs e_dev_crew_system_enter_codeArgs2 = new e_dev_crew_system_enter_codeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_enter_codeArgs2.A0 = value;
			dto = e_dev_crew_system_enter_codeArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_inviteArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_inviteArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_inviteArgs e_dev_crew_system_inviteArgs2 = new e_dev_crew_system_inviteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_inviteArgs2.A0 = value;
			dto = e_dev_crew_system_inviteArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_kickArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_kickArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_kickArgs e_dev_crew_system_kickArgs2 = new e_dev_crew_system_kickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_kickArgs2.A0 = value;
			dto = e_dev_crew_system_kickArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_leaveArgs
	{
		public static bool TryParse(object[] wire, out e_dev_crew_system_leaveArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_leaveArgs e_dev_crew_system_leaveArgs2 = new e_dev_crew_system_leaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_crew_system_leaveArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_set_commanderArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_set_commanderArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_set_commanderArgs e_dev_crew_system_set_commanderArgs2 = new e_dev_crew_system_set_commanderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_set_commanderArgs2.A0 = value;
			dto = e_dev_crew_system_set_commanderArgs2;
			return true;
		}
	}

	public sealed class e_dev_crew_system_set_leaderArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_crew_system_set_leaderArgs dto, out string error)
		{
			error = null;
			e_dev_crew_system_set_leaderArgs e_dev_crew_system_set_leaderArgs2 = new e_dev_crew_system_set_leaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_crew_system_set_leaderArgs2.A0 = value;
			dto = e_dev_crew_system_set_leaderArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_buyArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_gun_shop_buyArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_buyArgs e_dev_gun_shop_buyArgs2 = new e_dev_gun_shop_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buyArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buyArgs2.A2 = value3;
			dto = e_dev_gun_shop_buyArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_buy_modificationArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_gun_shop_buy_modificationArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_buy_modificationArgs e_dev_gun_shop_buy_modificationArgs2 = new e_dev_gun_shop_buy_modificationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buy_modificationArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buy_modificationArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buy_modificationArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			e_dev_gun_shop_buy_modificationArgs2.A3 = value4;
			dto = e_dev_gun_shop_buy_modificationArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_exitArgs
	{
		public static bool TryParse(object[] wire, out e_dev_gun_shop_exitArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_exitArgs e_dev_gun_shop_exitArgs2 = new e_dev_gun_shop_exitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_gun_shop_exitArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_get_modificationsArgs
	{
		public static bool TryParse(object[] wire, out e_dev_gun_shop_get_modificationsArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_get_modificationsArgs e_dev_gun_shop_get_modificationsArgs2 = new e_dev_gun_shop_get_modificationsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_gun_shop_get_modificationsArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_select_weaponArgs
	{
		public static bool TryParse(object[] wire, out e_dev_gun_shop_select_weaponArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_select_weaponArgs e_dev_gun_shop_select_weaponArgs2 = new e_dev_gun_shop_select_weaponArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_gun_shop_select_weaponArgs2;
			return true;
		}
	}

	public sealed class e_dev_gun_shop_set_weapon_componentArgs
	{
		public static bool TryParse(object[] wire, out e_dev_gun_shop_set_weapon_componentArgs dto, out string error)
		{
			error = null;
			e_dev_gun_shop_set_weapon_componentArgs e_dev_gun_shop_set_weapon_componentArgs2 = new e_dev_gun_shop_set_weapon_componentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_gun_shop_set_weapon_componentArgs2;
			return true;
		}
	}

	public sealed class e_dev_intro_retryUiArgs
	{
		public static bool TryParse(object[] wire, out e_dev_intro_retryUiArgs dto, out string error)
		{
			error = null;
			e_dev_intro_retryUiArgs e_dev_intro_retryUiArgs2 = new e_dev_intro_retryUiArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_intro_retryUiArgs2;
			return true;
		}
	}

	public sealed class e_dev_intro_set_positionArgs
	{
		public static bool TryParse(object[] wire, out e_dev_intro_set_positionArgs dto, out string error)
		{
			error = null;
			e_dev_intro_set_positionArgs e_dev_intro_set_positionArgs2 = new e_dev_intro_set_positionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_intro_set_positionArgs2;
			return true;
		}
	}

	public sealed class e_dev_intro_startArgs
	{
		public static bool TryParse(object[] wire, out e_dev_intro_startArgs dto, out string error)
		{
			error = null;
			e_dev_intro_startArgs e_dev_intro_startArgs2 = new e_dev_intro_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_intro_startArgs2;
			return true;
		}
	}

	public sealed class e_dev_intro_stopArgs
	{
		public static bool TryParse(object[] wire, out e_dev_intro_stopArgs dto, out string error)
		{
			error = null;
			e_dev_intro_stopArgs e_dev_intro_stopArgs2 = new e_dev_intro_stopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_intro_stopArgs2;
			return true;
		}
	}

	public sealed class e_dev_intro_switch_sceneArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_intro_switch_sceneArgs dto, out string error)
		{
			error = null;
			e_dev_intro_switch_sceneArgs e_dev_intro_switch_sceneArgs2 = new e_dev_intro_switch_sceneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_intro_switch_sceneArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			e_dev_intro_switch_sceneArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = e_dev_intro_switch_sceneArgs2;
			return true;
		}
	}

	public sealed class e_dev_object_rotator_toggleArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_object_rotator_toggleArgs dto, out string error)
		{
			error = null;
			e_dev_object_rotator_toggleArgs e_dev_object_rotator_toggleArgs2 = new e_dev_object_rotator_toggleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_object_rotator_toggleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_object_rotator_toggleArgs2;
			return true;
		}
	}

	public sealed class e_dev_softcheck_stopArgs
	{
		public static bool TryParse(object[] wire, out e_dev_softcheck_stopArgs dto, out string error)
		{
			error = null;
			e_dev_softcheck_stopArgs e_dev_softcheck_stopArgs2 = new e_dev_softcheck_stopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_softcheck_stopArgs2;
			return true;
		}
	}

	public sealed class e_dev_sound_timeDataArgs
	{
		public static bool TryParse(object[] wire, out e_dev_sound_timeDataArgs dto, out string error)
		{
			error = null;
			e_dev_sound_timeDataArgs e_dev_sound_timeDataArgs2 = new e_dev_sound_timeDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_sound_timeDataArgs2;
			return true;
		}
	}

	public sealed class e_dev_sounds_createdArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_sounds_createdArgs dto, out string error)
		{
			error = null;
			e_dev_sounds_createdArgs e_dev_sounds_createdArgs2 = new e_dev_sounds_createdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_sounds_createdArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_sounds_createdArgs2;
			return true;
		}
	}

	public sealed class e_dev_sounds_destroyArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_sounds_destroyArgs dto, out string error)
		{
			error = null;
			e_dev_sounds_destroyArgs e_dev_sounds_destroyArgs2 = new e_dev_sounds_destroyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_sounds_destroyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_sounds_destroyArgs2;
			return true;
		}
	}

	public sealed class e_dev_sounds_set_mutedArgs
	{
		public static bool TryParse(object[] wire, out e_dev_sounds_set_mutedArgs dto, out string error)
		{
			error = null;
			e_dev_sounds_set_mutedArgs e_dev_sounds_set_mutedArgs2 = new e_dev_sounds_set_mutedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_sounds_set_mutedArgs2;
			return true;
		}
	}

	public sealed class e_dev_sounds_set_pausedArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_sounds_set_pausedArgs dto, out string error)
		{
			error = null;
			e_dev_sounds_set_pausedArgs e_dev_sounds_set_pausedArgs2 = new e_dev_sounds_set_pausedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_sounds_set_pausedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_sounds_set_pausedArgs2;
			return true;
		}
	}

	public sealed class e_dev_sounds_uodateArgs
	{
		public static bool TryParse(object[] wire, out e_dev_sounds_uodateArgs dto, out string error)
		{
			error = null;
			e_dev_sounds_uodateArgs e_dev_sounds_uodateArgs2 = new e_dev_sounds_uodateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_sounds_uodateArgs2;
			return true;
		}
	}

	public sealed class e_dev_vehicleAudio_serverArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_vehicleAudio_serverArgs dto, out string error)
		{
			error = null;
			e_dev_vehicleAudio_serverArgs e_dev_vehicleAudio_serverArgs2 = new e_dev_vehicleAudio_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_vehicleAudio_serverArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = e_dev_vehicleAudio_serverArgs2;
			return true;
		}
	}

	public sealed class e_dev_vehicleMarket_place_actionArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_vehicleMarket_place_actionArgs dto, out string error)
		{
			error = null;
			e_dev_vehicleMarket_place_actionArgs e_dev_vehicleMarket_place_actionArgs2 = new e_dev_vehicleMarket_place_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_vehicleMarket_place_actionArgs2.A0 = value;
			dto = e_dev_vehicleMarket_place_actionArgs2;
			return true;
		}
	}

	public sealed class e_dev_vehicleMarket_vehicle_interactionArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_vehicleMarket_vehicle_interactionArgs dto, out string error)
		{
			error = null;
			e_dev_vehicleMarket_vehicle_interactionArgs e_dev_vehicleMarket_vehicle_interactionArgs2 = new e_dev_vehicleMarket_vehicle_interactionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			e_dev_vehicleMarket_vehicle_interactionArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_vehicleMarket_vehicle_interactionArgs2.A1 = value;
			dto = e_dev_vehicleMarket_vehicle_interactionArgs2;
			return true;
		}
	}

	public sealed class e_dev_wantedMenu_cancelArgs
	{
		public static bool TryParse(object[] wire, out e_dev_wantedMenu_cancelArgs dto, out string error)
		{
			error = null;
			e_dev_wantedMenu_cancelArgs e_dev_wantedMenu_cancelArgs2 = new e_dev_wantedMenu_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_wantedMenu_cancelArgs2;
			return true;
		}
	}

	public sealed class e_dev_wantedMenu_submitArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out e_dev_wantedMenu_submitArgs dto, out string error)
		{
			error = null;
			e_dev_wantedMenu_submitArgs e_dev_wantedMenu_submitArgs2 = new e_dev_wantedMenu_submitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e_dev_wantedMenu_submitArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			e_dev_wantedMenu_submitArgs2.A1 = value2;
			dto = e_dev_wantedMenu_submitArgs2;
			return true;
		}
	}

	public sealed class e_dev_whistle_syncArgs
	{
		public static bool TryParse(object[] wire, out e_dev_whistle_syncArgs dto, out string error)
		{
			error = null;
			e_dev_whistle_syncArgs e_dev_whistle_syncArgs2 = new e_dev_whistle_syncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e_dev_whistle_syncArgs2;
			return true;
		}
	}

	public sealed class ecosyncArgs
	{
		public static bool TryParse(object[] wire, out ecosyncArgs dto, out string error)
		{
			error = null;
			ecosyncArgs ecosyncArgs2 = new ecosyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ecosyncArgs2;
			return true;
		}
	}

	public sealed class electionsArgs
	{
		public static bool TryParse(object[] wire, out electionsArgs dto, out string error)
		{
			error = null;
			electionsArgs electionsArgs2 = new electionsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = electionsArgs2;
			return true;
		}
	}

	public sealed class elogArgs
	{
		public static bool TryParse(object[] wire, out elogArgs dto, out string error)
		{
			error = null;
			elogArgs elogArgs2 = new elogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = elogArgs2;
			return true;
		}
	}

	public sealed class emailfixArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out emailfixArgs dto, out string error)
		{
			error = null;
			emailfixArgs emailfixArgs2 = new emailfixArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			emailfixArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			emailfixArgs2.A1 = value2;
			dto = emailfixArgs2;
			return true;
		}
	}

	public sealed class emailfix_ingameArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out emailfix_ingameArgs dto, out string error)
		{
			error = null;
			emailfix_ingameArgs emailfix_ingameArgs2 = new emailfix_ingameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			emailfix_ingameArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			emailfix_ingameArgs2.A1 = value2;
			dto = emailfix_ingameArgs2;
			return true;
		}
	}

	public sealed class enablefuncArgs
	{
		public static bool TryParse(object[] wire, out enablefuncArgs dto, out string error)
		{
			error = null;
			enablefuncArgs enablefuncArgs2 = new enablefuncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = enablefuncArgs2;
			return true;
		}
	}

	public sealed class engineCarPressedArgs
	{
		public static bool TryParse(object[] wire, out engineCarPressedArgs dto, out string error)
		{
			error = null;
			engineCarPressedArgs engineCarPressedArgs2 = new engineCarPressedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = engineCarPressedArgs2;
			return true;
		}
	}

	public sealed class entityControllerChangeArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out entityControllerChangeArgs dto, out string error)
		{
			error = null;
			entityControllerChangeArgs entityControllerChangeArgs2 = new entityControllerChangeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			entityControllerChangeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			entityControllerChangeArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = entityControllerChangeArgs2;
			return true;
		}
	}

	public sealed class entityStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out entityStreamInArgs dto, out string error)
		{
			error = null;
			entityStreamInArgs entityStreamInArgs2 = new entityStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			entityStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = entityStreamInArgs2;
			return true;
		}
	}

	public sealed class entityStreamOutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out entityStreamOutArgs dto, out string error)
		{
			error = null;
			entityStreamOutArgs entityStreamOutArgs2 = new entityStreamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			entityStreamOutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = entityStreamOutArgs2;
			return true;
		}
	}

	public sealed class Event_security_violationArgs
	{
		public static bool TryParse(object[] wire, out Event_security_violationArgs dto, out string error)
		{
			error = null;
			Event_security_violationArgs event_security_violationArgs = new Event_security_violationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = event_security_violationArgs;
			return true;
		}
	}

	public sealed class event_statsArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out event_statsArgs dto, out string error)
		{
			error = null;
			event_statsArgs event_statsArgs2 = new event_statsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			event_statsArgs2.A0 = value;
			dto = event_statsArgs2;
			return true;
		}
	}

	public sealed class eventsMenuHideArgs
	{
		public static bool TryParse(object[] wire, out eventsMenuHideArgs dto, out string error)
		{
			error = null;
			eventsMenuHideArgs eventsMenuHideArgs2 = new eventsMenuHideArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = eventsMenuHideArgs2;
			return true;
		}
	}

	public sealed class exitreportArgs
	{
		public static bool TryParse(object[] wire, out exitreportArgs dto, out string error)
		{
			error = null;
			exitreportArgs exitreportArgs2 = new exitreportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = exitreportArgs2;
			return true;
		}
	}

	public sealed class expiredArgs
	{
		public static bool TryParse(object[] wire, out expiredArgs dto, out string error)
		{
			error = null;
			expiredArgs expiredArgs2 = new expiredArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = expiredArgs2;
			return true;
		}
	}

	public sealed class explosionArgs
	{
		public static bool TryParse(object[] wire, out explosionArgs dto, out string error)
		{
			error = null;
			explosionArgs explosionArgs2 = new explosionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = explosionArgs2;
			return true;
		}
	}

	public sealed class expmultiplierArgs
	{
		public static bool TryParse(object[] wire, out expmultiplierArgs dto, out string error)
		{
			error = null;
			expmultiplierArgs expmultiplierArgs2 = new expmultiplierArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = expmultiplierArgs2;
			return true;
		}
	}

	public sealed class favoritesArgs
	{
		public static bool TryParse(object[] wire, out favoritesArgs dto, out string error)
		{
			error = null;
			favoritesArgs favoritesArgs2 = new favoritesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = favoritesArgs2;
			return true;
		}
	}

	public sealed class fbigunArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out fbigunArgs dto, out string error)
		{
			error = null;
			fbigunArgs fbigunArgs2 = new fbigunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			fbigunArgs2.A0 = value;
			dto = fbigunArgs2;
			return true;
		}
	}

	public sealed class fbigunsArgs
	{
		public static bool TryParse(object[] wire, out fbigunsArgs dto, out string error)
		{
			error = null;
			fbigunsArgs fbigunsArgs2 = new fbigunsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fbigunsArgs2;
			return true;
		}
	}

	public sealed class fbiliftArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out fbiliftArgs dto, out string error)
		{
			error = null;
			fbiliftArgs fbiliftArgs2 = new fbiliftArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			fbiliftArgs2.A0 = value;
			dto = fbiliftArgs2;
			return true;
		}
	}

	public sealed class fclearArgs
	{
		public static bool TryParse(object[] wire, out fclearArgs dto, out string error)
		{
			error = null;
			fclearArgs fclearArgs2 = new fclearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fclearArgs2;
			return true;
		}
	}

	public sealed class fixcarArgs
	{
		public static bool TryParse(object[] wire, out fixcarArgs dto, out string error)
		{
			error = null;
			fixcarArgs fixcarArgs2 = new fixcarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fixcarArgs2;
			return true;
		}
	}

	public sealed class fixcaridArgs
	{
		public static bool TryParse(object[] wire, out fixcaridArgs dto, out string error)
		{
			error = null;
			fixcaridArgs fixcaridArgs2 = new fixcaridArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fixcaridArgs2;
			return true;
		}
	}

	public sealed class flipArgs
	{
		public static bool TryParse(object[] wire, out flipArgs dto, out string error)
		{
			error = null;
			flipArgs flipArgs2 = new flipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = flipArgs2;
			return true;
		}
	}

	public sealed class forbessyncArgs
	{
		public static bool TryParse(object[] wire, out forbessyncArgs dto, out string error)
		{
			error = null;
			forbessyncArgs forbessyncArgs2 = new forbessyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = forbessyncArgs2;
			return true;
		}
	}

	public sealed class fraction_heavyArgs
	{
		public static bool TryParse(object[] wire, out fraction_heavyArgs dto, out string error)
		{
			error = null;
			fraction_heavyArgs fraction_heavyArgs2 = new fraction_heavyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fraction_heavyArgs2;
			return true;
		}
	}

	public sealed class fraction_lightArgs
	{
		public static bool TryParse(object[] wire, out fraction_lightArgs dto, out string error)
		{
			error = null;
			fraction_lightArgs fraction_lightArgs2 = new fraction_lightArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fraction_lightArgs2;
			return true;
		}
	}

	public sealed class fraction_lift_merryweatherArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out fraction_lift_merryweatherArgs dto, out string error)
		{
			error = null;
			fraction_lift_merryweatherArgs fraction_lift_merryweatherArgs2 = new fraction_lift_merryweatherArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			fraction_lift_merryweatherArgs2.A0 = value;
			dto = fraction_lift_merryweatherArgs2;
			return true;
		}
	}

	public sealed class freezeorgArgs
	{
		public static bool TryParse(object[] wire, out freezeorgArgs dto, out string error)
		{
			error = null;
			freezeorgArgs freezeorgArgs2 = new freezeorgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = freezeorgArgs2;
			return true;
		}
	}

	public sealed class fsetcmdArgs
	{
		public static bool TryParse(object[] wire, out fsetcmdArgs dto, out string error)
		{
			error = null;
			fsetcmdArgs fsetcmdArgs2 = new fsetcmdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = fsetcmdArgs2;
			return true;
		}
	}

	public sealed class funcreportArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out funcreportArgs dto, out string error)
		{
			error = null;
			funcreportArgs funcreportArgs2 = new funcreportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			funcreportArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			funcreportArgs2.A1 = value2;
			dto = funcreportArgs2;
			return true;
		}
	}

	public sealed class gangmisArgs
	{
		public static bool TryParse(object[] wire, out gangmisArgs dto, out string error)
		{
			error = null;
			gangmisArgs gangmisArgs2 = new gangmisArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gangmisArgs2;
			return true;
		}
	}

	public sealed class getloginArgs
	{
		public static bool TryParse(object[] wire, out getloginArgs dto, out string error)
		{
			error = null;
			getloginArgs getloginArgs2 = new getloginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = getloginArgs2;
			return true;
		}
	}

	public sealed class getTCArgs
	{
		public static bool TryParse(object[] wire, out getTCArgs dto, out string error)
		{
			error = null;
			getTCArgs getTCArgs2 = new getTCArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = getTCArgs2;
			return true;
		}
	}

	public sealed class getvipArgs
	{
		public static bool TryParse(object[] wire, out getvipArgs dto, out string error)
		{
			error = null;
			getvipArgs getvipArgs2 = new getvipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = getvipArgs2;
			return true;
		}
	}

	public sealed class give_armor_skinArgs
	{
		public static bool TryParse(object[] wire, out give_armor_skinArgs dto, out string error)
		{
			error = null;
			give_armor_skinArgs give_armor_skinArgs2 = new give_armor_skinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = give_armor_skinArgs2;
			return true;
		}
	}

	public sealed class give_frac_armorArgs
	{
		public static bool TryParse(object[] wire, out give_frac_armorArgs dto, out string error)
		{
			error = null;
			give_frac_armorArgs give_frac_armorArgs2 = new give_frac_armorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = give_frac_armorArgs2;
			return true;
		}
	}

	public sealed class giveammoArgs
	{
		public static bool TryParse(object[] wire, out giveammoArgs dto, out string error)
		{
			error = null;
			giveammoArgs giveammoArgs2 = new giveammoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = giveammoArgs2;
			return true;
		}
	}

	public sealed class givecamArgs
	{
		public static bool TryParse(object[] wire, out givecamArgs dto, out string error)
		{
			error = null;
			givecamArgs givecamArgs2 = new givecamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givecamArgs2;
			return true;
		}
	}

	public sealed class givecarnumberArgs
	{
		public static bool TryParse(object[] wire, out givecarnumberArgs dto, out string error)
		{
			error = null;
			givecarnumberArgs givecarnumberArgs2 = new givecarnumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givecarnumberArgs2;
			return true;
		}
	}

	public sealed class giveclothesArgs
	{
		public static bool TryParse(object[] wire, out giveclothesArgs dto, out string error)
		{
			error = null;
			giveclothesArgs giveclothesArgs2 = new giveclothesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = giveclothesArgs2;
			return true;
		}
	}

	public sealed class giveexpArgs
	{
		public static bool TryParse(object[] wire, out giveexpArgs dto, out string error)
		{
			error = null;
			giveexpArgs giveexpArgs2 = new giveexpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = giveexpArgs2;
			return true;
		}
	}

	public sealed class givegunArgs
	{
		public static bool TryParse(object[] wire, out givegunArgs dto, out string error)
		{
			error = null;
			givegunArgs givegunArgs2 = new givegunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givegunArgs2;
			return true;
		}
	}

	public sealed class givegun_full_minArgs
	{
		public static bool TryParse(object[] wire, out givegun_full_minArgs dto, out string error)
		{
			error = null;
			givegun_full_minArgs givegun_full_minArgs2 = new givegun_full_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givegun_full_minArgs2;
			return true;
		}
	}

	public sealed class givegun_heavy_minArgs
	{
		public static bool TryParse(object[] wire, out givegun_heavy_minArgs dto, out string error)
		{
			error = null;
			givegun_heavy_minArgs givegun_heavy_minArgs2 = new givegun_heavy_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givegun_heavy_minArgs2;
			return true;
		}
	}

	public sealed class givehcArgs
	{
		public static bool TryParse(object[] wire, out givehcArgs dto, out string error)
		{
			error = null;
			givehcArgs givehcArgs2 = new givehcArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givehcArgs2;
			return true;
		}
	}

	public sealed class givehcradArgs
	{
		public static bool TryParse(object[] wire, out givehcradArgs dto, out string error)
		{
			error = null;
			givehcradArgs givehcradArgs2 = new givehcradArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givehcradArgs2;
			return true;
		}
	}

	public sealed class givelvlArgs
	{
		public static bool TryParse(object[] wire, out givelvlArgs dto, out string error)
		{
			error = null;
			givelvlArgs givelvlArgs2 = new givelvlArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givelvlArgs2;
			return true;
		}
	}

	public sealed class givemoneyArgs
	{
		public static bool TryParse(object[] wire, out givemoneyArgs dto, out string error)
		{
			error = null;
			givemoneyArgs givemoneyArgs2 = new givemoneyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givemoneyArgs2;
			return true;
		}
	}

	public sealed class giverubleArgs
	{
		public static bool TryParse(object[] wire, out giverubleArgs dto, out string error)
		{
			error = null;
			giverubleArgs giverubleArgs2 = new giverubleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = giverubleArgs2;
			return true;
		}
	}

	public sealed class giverubleallArgs
	{
		public static bool TryParse(object[] wire, out giverubleallArgs dto, out string error)
		{
			error = null;
			giverubleallArgs giverubleallArgs2 = new giverubleallArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = giverubleallArgs2;
			return true;
		}
	}

	public sealed class givetcoinsArgs
	{
		public static bool TryParse(object[] wire, out givetcoinsArgs dto, out string error)
		{
			error = null;
			givetcoinsArgs givetcoinsArgs2 = new givetcoinsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givetcoinsArgs2;
			return true;
		}
	}

	public sealed class givetcoinsallArgs
	{
		public static bool TryParse(object[] wire, out givetcoinsallArgs dto, out string error)
		{
			error = null;
			givetcoinsallArgs givetcoinsallArgs2 = new givetcoinsallArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givetcoinsallArgs2;
			return true;
		}
	}

	public sealed class givevipArgs
	{
		public static bool TryParse(object[] wire, out givevipArgs dto, out string error)
		{
			error = null;
			givevipArgs givevipArgs2 = new givevipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = givevipArgs2;
			return true;
		}
	}

	public sealed class GLASS_FILL_TIME_SECArgs
	{
		public static bool TryParse(object[] wire, out GLASS_FILL_TIME_SECArgs dto, out string error)
		{
			error = null;
			GLASS_FILL_TIME_SECArgs gLASS_FILL_TIME_SECArgs = new GLASS_FILL_TIME_SECArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_FILL_TIME_SECArgs;
			return true;
		}
	}

	public sealed class GLASS_HAS_PARTArgs
	{
		public static bool TryParse(object[] wire, out GLASS_HAS_PARTArgs dto, out string error)
		{
			error = null;
			GLASS_HAS_PARTArgs gLASS_HAS_PARTArgs = new GLASS_HAS_PARTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_HAS_PARTArgs;
			return true;
		}
	}

	public sealed class GLASS_IN_FACTORYArgs
	{
		public static bool TryParse(object[] wire, out GLASS_IN_FACTORYArgs dto, out string error)
		{
			error = null;
			GLASS_IN_FACTORYArgs gLASS_IN_FACTORYArgs = new GLASS_IN_FACTORYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_IN_FACTORYArgs;
			return true;
		}
	}

	public sealed class GLASS_MINIGAMEArgs
	{
		public static bool TryParse(object[] wire, out GLASS_MINIGAMEArgs dto, out string error)
		{
			error = null;
			GLASS_MINIGAMEArgs gLASS_MINIGAMEArgs = new GLASS_MINIGAMEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_MINIGAMEArgs;
			return true;
		}
	}

	public sealed class GLASS_MINIGAME_ATArgs
	{
		public static bool TryParse(object[] wire, out GLASS_MINIGAME_ATArgs dto, out string error)
		{
			error = null;
			GLASS_MINIGAME_ATArgs gLASS_MINIGAME_ATArgs = new GLASS_MINIGAME_ATArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_MINIGAME_ATArgs;
			return true;
		}
	}

	public sealed class GLASS_MINIGAME_CDArgs
	{
		public static bool TryParse(object[] wire, out GLASS_MINIGAME_CDArgs dto, out string error)
		{
			error = null;
			GLASS_MINIGAME_CDArgs gLASS_MINIGAME_CDArgs = new GLASS_MINIGAME_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_MINIGAME_CDArgs;
			return true;
		}
	}

	public sealed class GLASS_ON_WORKArgs
	{
		public static bool TryParse(object[] wire, out GLASS_ON_WORKArgs dto, out string error)
		{
			error = null;
			GLASS_ON_WORKArgs gLASS_ON_WORKArgs = new GLASS_ON_WORKArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_ON_WORKArgs;
			return true;
		}
	}

	public sealed class GLASS_PENDING_PAYArgs
	{
		public static bool TryParse(object[] wire, out GLASS_PENDING_PAYArgs dto, out string error)
		{
			error = null;
			GLASS_PENDING_PAYArgs gLASS_PENDING_PAYArgs = new GLASS_PENDING_PAYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_PENDING_PAYArgs;
			return true;
		}
	}

	public sealed class GLASS_SAND_RESERVEDArgs
	{
		public static bool TryParse(object[] wire, out GLASS_SAND_RESERVEDArgs dto, out string error)
		{
			error = null;
			GLASS_SAND_RESERVEDArgs gLASS_SAND_RESERVEDArgs = new GLASS_SAND_RESERVEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_SAND_RESERVEDArgs;
			return true;
		}
	}

	public sealed class GLASS_TP_CDArgs
	{
		public static bool TryParse(object[] wire, out GLASS_TP_CDArgs dto, out string error)
		{
			error = null;
			GLASS_TP_CDArgs gLASS_TP_CDArgs = new GLASS_TP_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_TP_CDArgs;
			return true;
		}
	}

	public sealed class GLASS_ZONE_EJECT_CDArgs
	{
		public static bool TryParse(object[] wire, out GLASS_ZONE_EJECT_CDArgs dto, out string error)
		{
			error = null;
			GLASS_ZONE_EJECT_CDArgs gLASS_ZONE_EJECT_CDArgs = new GLASS_ZONE_EJECT_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gLASS_ZONE_EJECT_CDArgs;
			return true;
		}
	}

	public sealed class glassblower_cancelArgs
	{
		public static bool TryParse(object[] wire, out glassblower_cancelArgs dto, out string error)
		{
			error = null;
			glassblower_cancelArgs glassblower_cancelArgs2 = new glassblower_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = glassblower_cancelArgs2;
			return true;
		}
	}

	public sealed class glassblower_finishArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out glassblower_finishArgs dto, out string error)
		{
			error = null;
			glassblower_finishArgs glassblower_finishArgs2 = new glassblower_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			glassblower_finishArgs2.A0 = value;
			dto = glassblower_finishArgs2;
			return true;
		}
	}

	public sealed class globalArgs
	{
		public static bool TryParse(object[] wire, out globalArgs dto, out string error)
		{
			error = null;
			globalArgs globalArgs2 = new globalArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = globalArgs2;
			return true;
		}
	}

	public sealed class global_escapeArgs
	{
		public static bool TryParse(object[] wire, out global_escapeArgs dto, out string error)
		{
			error = null;
			global_escapeArgs global_escapeArgs2 = new global_escapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = global_escapeArgs2;
			return true;
		}
	}

	public sealed class goadditemArgs
	{
		public static bool TryParse(object[] wire, out goadditemArgs dto, out string error)
		{
			error = null;
			goadditemArgs goadditemArgs2 = new goadditemArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = goadditemArgs2;
			return true;
		}
	}

	public sealed class goldArgs
	{
		public static bool TryParse(object[] wire, out goldArgs dto, out string error)
		{
			error = null;
			goldArgs goldArgs2 = new goldArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = goldArgs2;
			return true;
		}
	}

	public sealed class govgunArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out govgunArgs dto, out string error)
		{
			error = null;
			govgunArgs govgunArgs2 = new govgunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			govgunArgs2.A0 = value;
			dto = govgunArgs2;
			return true;
		}
	}

	public sealed class govgunsArgs
	{
		public static bool TryParse(object[] wire, out govgunsArgs dto, out string error)
		{
			error = null;
			govgunsArgs govgunsArgs2 = new govgunsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = govgunsArgs2;
			return true;
		}
	}

	public sealed class gps_clearPointArgs
	{
		public static bool TryParse(object[] wire, out gps_clearPointArgs dto, out string error)
		{
			error = null;
			gps_clearPointArgs gps_clearPointArgs2 = new gps_clearPointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gps_clearPointArgs2;
			return true;
		}
	}

	public sealed class gps_nameArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out gps_nameArgs dto, out string error)
		{
			error = null;
			gps_nameArgs gps_nameArgs2 = new gps_nameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			gps_nameArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = gps_nameArgs2;
			return true;
		}
	}

	public sealed class gps_pointDefaultArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out gps_pointDefaultArgs dto, out string error)
		{
			error = null;
			gps_pointDefaultArgs gps_pointDefaultArgs2 = new gps_pointDefaultArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			gps_pointDefaultArgs2.A0 = value;
			dto = gps_pointDefaultArgs2;
			return true;
		}
	}

	public sealed class gps_setPointArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out gps_setPointArgs dto, out string error)
		{
			error = null;
			gps_setPointArgs gps_setPointArgs2 = new gps_setPointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			gps_setPointArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = gps_setPointArgs2;
			return true;
		}
	}

	public sealed class grayArgs
	{
		public static bool TryParse(object[] wire, out grayArgs dto, out string error)
		{
			error = null;
			grayArgs grayArgs2 = new grayArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = grayArgs2;
			return true;
		}
	}

	public sealed class greenzoneArgs
	{
		public static bool TryParse(object[] wire, out greenzoneArgs dto, out string error)
		{
			error = null;
			greenzoneArgs greenzoneArgs2 = new greenzoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = greenzoneArgs2;
			return true;
		}
	}

	public sealed class gta5devmenu_reportTextInputFocusArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out gta5devmenu_reportTextInputFocusArgs dto, out string error)
		{
			error = null;
			gta5devmenu_reportTextInputFocusArgs gta5devmenu_reportTextInputFocusArgs2 = new gta5devmenu_reportTextInputFocusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			gta5devmenu_reportTextInputFocusArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = gta5devmenu_reportTextInputFocusArgs2;
			return true;
		}
	}

	public sealed class guiReadyArgs
	{
		public static bool TryParse(object[] wire, out guiReadyArgs dto, out string error)
		{
			error = null;
			guiReadyArgs guiReadyArgs2 = new guiReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = guiReadyArgs2;
			return true;
		}
	}

	public sealed class gunbanArgs
	{
		public static bool TryParse(object[] wire, out gunbanArgs dto, out string error)
		{
			error = null;
			gunbanArgs gunbanArgs2 = new gunbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = gunbanArgs2;
			return true;
		}
	}

	public sealed class hardbanArgs
	{
		public static bool TryParse(object[] wire, out hardbanArgs dto, out string error)
		{
			error = null;
			hardbanArgs hardbanArgs2 = new hardbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hardbanArgs2;
			return true;
		}
	}

	public sealed class hidemeArgs
	{
		public static bool TryParse(object[] wire, out hidemeArgs dto, out string error)
		{
			error = null;
			hidemeArgs hidemeArgs2 = new hidemeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hidemeArgs2;
			return true;
		}
	}

	public sealed class hidenickArgs
	{
		public static bool TryParse(object[] wire, out hidenickArgs dto, out string error)
		{
			error = null;
			hidenickArgs hidenickArgs2 = new hidenickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hidenickArgs2;
			return true;
		}
	}

	public sealed class hitmancancelArgs
	{
		public static bool TryParse(object[] wire, out hitmancancelArgs dto, out string error)
		{
			error = null;
			hitmancancelArgs hitmancancelArgs2 = new hitmancancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hitmancancelArgs2;
			return true;
		}
	}

	public sealed class hitmandailyArgs
	{
		public static bool TryParse(object[] wire, out hitmandailyArgs dto, out string error)
		{
			error = null;
			hitmandailyArgs hitmandailyArgs2 = new hitmandailyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hitmandailyArgs2;
			return true;
		}
	}

	public sealed class hitmanprotectArgs
	{
		public static bool TryParse(object[] wire, out hitmanprotectArgs dto, out string error)
		{
			error = null;
			hitmanprotectArgs hitmanprotectArgs2 = new hitmanprotectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hitmanprotectArgs2;
			return true;
		}
	}

	public sealed class hitmanresetArgs
	{
		public static bool TryParse(object[] wire, out hitmanresetArgs dto, out string error)
		{
			error = null;
			hitmanresetArgs hitmanresetArgs2 = new hitmanresetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hitmanresetArgs2;
			return true;
		}
	}

	public sealed class hitmanstatsArgs
	{
		public static bool TryParse(object[] wire, out hitmanstatsArgs dto, out string error)
		{
			error = null;
			hitmanstatsArgs hitmanstatsArgs2 = new hitmanstatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hitmanstatsArgs2;
			return true;
		}
	}

	public sealed class housechangeArgs
	{
		public static bool TryParse(object[] wire, out housechangeArgs dto, out string error)
		{
			error = null;
			housechangeArgs housechangeArgs2 = new housechangeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = housechangeArgs2;
			return true;
		}
	}

	public sealed class housechangetypeArgs
	{
		public static bool TryParse(object[] wire, out housechangetypeArgs dto, out string error)
		{
			error = null;
			housechangetypeArgs housechangetypeArgs2 = new housechangetypeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = housechangetypeArgs2;
			return true;
		}
	}

	public sealed class HouseRobbery_EndMinigameArgs
	{
		public static bool TryParse(object[] wire, out HouseRobbery_EndMinigameArgs dto, out string error)
		{
			error = null;
			HouseRobbery_EndMinigameArgs houseRobbery_EndMinigameArgs = new HouseRobbery_EndMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = houseRobbery_EndMinigameArgs;
			return true;
		}
	}

	public sealed class HouseRobbery_EndMinigameYArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out HouseRobbery_EndMinigameYArgs dto, out string error)
		{
			error = null;
			HouseRobbery_EndMinigameYArgs houseRobbery_EndMinigameYArgs = new HouseRobbery_EndMinigameYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			houseRobbery_EndMinigameYArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = houseRobbery_EndMinigameYArgs;
			return true;
		}
	}

	public sealed class HouseRobbery_FailMinigameArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out HouseRobbery_FailMinigameArgs dto, out string error)
		{
			error = null;
			HouseRobbery_FailMinigameArgs houseRobbery_FailMinigameArgs = new HouseRobbery_FailMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			houseRobbery_FailMinigameArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = houseRobbery_FailMinigameArgs;
			return true;
		}
	}

	public sealed class HouseRobbery_NoEndArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out HouseRobbery_NoEndArgs dto, out string error)
		{
			error = null;
			HouseRobbery_NoEndArgs houseRobbery_NoEndArgs = new HouseRobbery_NoEndArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			houseRobbery_NoEndArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = houseRobbery_NoEndArgs;
			return true;
		}
	}

	public sealed class housetypepriceArgs
	{
		public static bool TryParse(object[] wire, out housetypepriceArgs dto, out string error)
		{
			error = null;
			housetypepriceArgs housetypepriceArgs2 = new housetypepriceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = housetypepriceArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloudArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloudArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloudArgs https_cdn_trace_rp_com_cloudArgs2 = new https_cdn_trace_rp_com_cloudArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloudArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloud_animations_picturesArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloud_animations_picturesArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloud_animations_picturesArgs https_cdn_trace_rp_com_cloud_animations_picturesArgs2 = new https_cdn_trace_rp_com_cloud_animations_picturesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloud_animations_picturesArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs2 = new https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloud_inventoryItems_armorsArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs2 = new https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloud_inventoryItems_items_57_pngArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs2 = new https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloud_sound_happy_call_global_1_oggArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs2 = new https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_cloud_sound_happy_call_player_1_oggArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs2 = new https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_hud_f2menu_battlepass_roulette_pngArgs2;
			return true;
		}
	}

	public sealed class https_cdn_trace_rp_com_img_avatar_male_svgArgs
	{
		public static bool TryParse(object[] wire, out https_cdn_trace_rp_com_img_avatar_male_svgArgs dto, out string error)
		{
			error = null;
			https_cdn_trace_rp_com_img_avatar_male_svgArgs https_cdn_trace_rp_com_img_avatar_male_svgArgs2 = new https_cdn_trace_rp_com_img_avatar_male_svgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cdn_trace_rp_com_img_avatar_male_svgArgs2;
			return true;
		}
	}

	public sealed class https_cloud_trace_rp_com_delete_phpArgs
	{
		public static bool TryParse(object[] wire, out https_cloud_trace_rp_com_delete_phpArgs dto, out string error)
		{
			error = null;
			https_cloud_trace_rp_com_delete_phpArgs https_cloud_trace_rp_com_delete_phpArgs2 = new https_cloud_trace_rp_com_delete_phpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = https_cloud_trace_rp_com_delete_phpArgs2;
			return true;
		}
	}

	public sealed class hud_kill_clearArgs
	{
		public static bool TryParse(object[] wire, out hud_kill_clearArgs dto, out string error)
		{
			error = null;
			hud_kill_clearArgs hud_kill_clearArgs2 = new hud_kill_clearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = hud_kill_clearArgs2;
			return true;
		}
	}

	public sealed class hud_tipArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out hud_tipArgs dto, out string error)
		{
			error = null;
			hud_tipArgs hud_tipArgs2 = new hud_tipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			hud_tipArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			hud_tipArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = hud_tipArgs2;
			return true;
		}
	}

	public sealed class idArgs
	{
		public static bool TryParse(object[] wire, out idArgs dto, out string error)
		{
			error = null;
			idArgs idArgs2 = new idArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = idArgs2;
			return true;
		}
	}

	public sealed class idcardArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out idcardArgs dto, out string error)
		{
			error = null;
			idcardArgs idcardArgs2 = new idcardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			idcardArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = idcardArgs2;
			return true;
		}
	}

	public sealed class inGreenZoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out inGreenZoneArgs dto, out string error)
		{
			error = null;
			inGreenZoneArgs inGreenZoneArgs2 = new inGreenZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			inGreenZoneArgs2.A0 = value;
			dto = inGreenZoneArgs2;
			return true;
		}
	}

	public sealed class initAwardsArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out initAwardsArgs dto, out string error)
		{
			error = null;
			initAwardsArgs initAwardsArgs2 = new initAwardsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			initAwardsArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = initAwardsArgs2;
			return true;
		}
	}

	public sealed class initCustomizationCharsDataArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public static bool TryParse(object[] wire, out initCustomizationCharsDataArgs dto, out string error)
		{
			error = null;
			initCustomizationCharsDataArgs initCustomizationCharsDataArgs2 = new initCustomizationCharsDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			initCustomizationCharsDataArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			initCustomizationCharsDataArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			initCustomizationCharsDataArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			initCustomizationCharsDataArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			dto = initCustomizationCharsDataArgs2;
			return true;
		}
	}

	public sealed class inputArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out inputArgs dto, out string error)
		{
			error = null;
			inputArgs inputArgs2 = new inputArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			inputArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = inputArgs2;
			return true;
		}
	}

	public sealed class inputCallbackArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out inputCallbackArgs dto, out string error)
		{
			error = null;
			inputCallbackArgs inputCallbackArgs2 = new inputCallbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			inputCallbackArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			inputCallbackArgs2.A1 = value2;
			dto = inputCallbackArgs2;
			return true;
		}
	}

	public sealed class inSniperSafeZoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out inSniperSafeZoneArgs dto, out string error)
		{
			error = null;
			inSniperSafeZoneArgs inSniperSafeZoneArgs2 = new inSniperSafeZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			inSniperSafeZoneArgs2.A0 = value;
			dto = inSniperSafeZoneArgs2;
			return true;
		}
	}

	public sealed class invArgs
	{
		public static bool TryParse(object[] wire, out invArgs dto, out string error)
		{
			error = null;
			invArgs invArgs2 = new invArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = invArgs2;
			return true;
		}
	}

	public sealed class invisibleArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out invisibleArgs dto, out string error)
		{
			error = null;
			invisibleArgs invisibleArgs2 = new invisibleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			invisibleArgs2.A0 = value;
			dto = invisibleArgs2;
			return true;
		}
	}

	public sealed class invisible_posArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out invisible_posArgs dto, out string error)
		{
			error = null;
			invisible_posArgs invisible_posArgs2 = new invisible_posArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			invisible_posArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			invisible_posArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			invisible_posArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			invisible_posArgs2.A3 = value4;
			dto = invisible_posArgs2;
			return true;
		}
	}

	public sealed class IRON_HAS_PARTArgs
	{
		public static bool TryParse(object[] wire, out IRON_HAS_PARTArgs dto, out string error)
		{
			error = null;
			IRON_HAS_PARTArgs iRON_HAS_PARTArgs = new IRON_HAS_PARTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_HAS_PARTArgs;
			return true;
		}
	}

	public sealed class IRON_IN_FACTORYArgs
	{
		public static bool TryParse(object[] wire, out IRON_IN_FACTORYArgs dto, out string error)
		{
			error = null;
			IRON_IN_FACTORYArgs iRON_IN_FACTORYArgs = new IRON_IN_FACTORYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_IN_FACTORYArgs;
			return true;
		}
	}

	public sealed class IRON_MINIGAMEArgs
	{
		public static bool TryParse(object[] wire, out IRON_MINIGAMEArgs dto, out string error)
		{
			error = null;
			IRON_MINIGAMEArgs iRON_MINIGAMEArgs = new IRON_MINIGAMEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_MINIGAMEArgs;
			return true;
		}
	}

	public sealed class IRON_MINIGAME_ATArgs
	{
		public static bool TryParse(object[] wire, out IRON_MINIGAME_ATArgs dto, out string error)
		{
			error = null;
			IRON_MINIGAME_ATArgs iRON_MINIGAME_ATArgs = new IRON_MINIGAME_ATArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_MINIGAME_ATArgs;
			return true;
		}
	}

	public sealed class IRON_MINIGAME_CDArgs
	{
		public static bool TryParse(object[] wire, out IRON_MINIGAME_CDArgs dto, out string error)
		{
			error = null;
			IRON_MINIGAME_CDArgs iRON_MINIGAME_CDArgs = new IRON_MINIGAME_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_MINIGAME_CDArgs;
			return true;
		}
	}

	public sealed class IRON_ON_WORKArgs
	{
		public static bool TryParse(object[] wire, out IRON_ON_WORKArgs dto, out string error)
		{
			error = null;
			IRON_ON_WORKArgs iRON_ON_WORKArgs = new IRON_ON_WORKArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_ON_WORKArgs;
			return true;
		}
	}

	public sealed class IRON_PENDING_PAYArgs
	{
		public static bool TryParse(object[] wire, out IRON_PENDING_PAYArgs dto, out string error)
		{
			error = null;
			IRON_PENDING_PAYArgs iRON_PENDING_PAYArgs = new IRON_PENDING_PAYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_PENDING_PAYArgs;
			return true;
		}
	}

	public sealed class IRON_RESERVEDArgs
	{
		public static bool TryParse(object[] wire, out IRON_RESERVEDArgs dto, out string error)
		{
			error = null;
			IRON_RESERVEDArgs iRON_RESERVEDArgs = new IRON_RESERVEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_RESERVEDArgs;
			return true;
		}
	}

	public sealed class IRON_TP_CDArgs
	{
		public static bool TryParse(object[] wire, out IRON_TP_CDArgs dto, out string error)
		{
			error = null;
			IRON_TP_CDArgs iRON_TP_CDArgs = new IRON_TP_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_TP_CDArgs;
			return true;
		}
	}

	public sealed class IRON_ZONE_EJECT_CDArgs
	{
		public static bool TryParse(object[] wire, out IRON_ZONE_EJECT_CDArgs dto, out string error)
		{
			error = null;
			IRON_ZONE_EJECT_CDArgs iRON_ZONE_EJECT_CDArgs = new IRON_ZONE_EJECT_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = iRON_ZONE_EJECT_CDArgs;
			return true;
		}
	}

	public sealed class IsCompensationArgs
	{
		public static bool TryParse(object[] wire, out IsCompensationArgs dto, out string error)
		{
			error = null;
			IsCompensationArgs isCompensationArgs = new IsCompensationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = isCompensationArgs;
			return true;
		}
	}

	public sealed class ishardArgs
	{
		public static bool TryParse(object[] wire, out ishardArgs dto, out string error)
		{
			error = null;
			ishardArgs ishardArgs2 = new ishardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ishardArgs2;
			return true;
		}
	}

	public sealed class isListArgs
	{
		public static bool TryParse(object[] wire, out isListArgs dto, out string error)
		{
			error = null;
			isListArgs isListArgs2 = new isListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = isListArgs2;
			return true;
		}
	}

	public sealed class IsSafeZoneArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out IsSafeZoneArgs dto, out string error)
		{
			error = null;
			IsSafeZoneArgs isSafeZoneArgs = new IsSafeZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			isSafeZoneArgs.A0 = value;
			dto = isSafeZoneArgs;
			return true;
		}
	}

	public sealed class jailArgs
	{
		public static bool TryParse(object[] wire, out jailArgs dto, out string error)
		{
			error = null;
			jailArgs jailArgs2 = new jailArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = jailArgs2;
			return true;
		}
	}

	public sealed class JOB_TREEArgs
	{
		public static bool TryParse(object[] wire, out JOB_TREEArgs dto, out string error)
		{
			error = null;
			JOB_TREEArgs jOB_TREEArgs = new JOB_TREEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = jOB_TREEArgs;
			return true;
		}
	}

	public sealed class job_forceReleaseArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out job_forceReleaseArgs dto, out string error)
		{
			error = null;
			job_forceReleaseArgs job_forceReleaseArgs2 = new job_forceReleaseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			job_forceReleaseArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = job_forceReleaseArgs2;
			return true;
		}
	}

	public sealed class KachalkaProcessEndArgs
	{
		public static bool TryParse(object[] wire, out KachalkaProcessEndArgs dto, out string error)
		{
			error = null;
			KachalkaProcessEndArgs kachalkaProcessEndArgs = new KachalkaProcessEndArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = kachalkaProcessEndArgs;
			return true;
		}
	}

	public sealed class kamikazeArgs
	{
		public static bool TryParse(object[] wire, out kamikazeArgs dto, out string error)
		{
			error = null;
			kamikazeArgs kamikazeArgs2 = new kamikazeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = kamikazeArgs2;
			return true;
		}
	}

	public sealed class keyClamp_cancelArgs
	{
		public static bool TryParse(object[] wire, out keyClamp_cancelArgs dto, out string error)
		{
			error = null;
			keyClamp_cancelArgs keyClamp_cancelArgs2 = new keyClamp_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = keyClamp_cancelArgs2;
			return true;
		}
	}

	public sealed class keyClamp_endArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out keyClamp_endArgs dto, out string error)
		{
			error = null;
			keyClamp_endArgs keyClamp_endArgs2 = new keyClamp_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			keyClamp_endArgs2.A0 = value;
			dto = keyClamp_endArgs2;
			return true;
		}
	}

	public sealed class keyClamp_keyDownArgs
	{
		public static bool TryParse(object[] wire, out keyClamp_keyDownArgs dto, out string error)
		{
			error = null;
			keyClamp_keyDownArgs keyClamp_keyDownArgs2 = new keyClamp_keyDownArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = keyClamp_keyDownArgs2;
			return true;
		}
	}

	public sealed class keysMinigame_endArgs
	{
		public static bool TryParse(object[] wire, out keysMinigame_endArgs dto, out string error)
		{
			error = null;
			keysMinigame_endArgs keysMinigame_endArgs2 = new keysMinigame_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = keysMinigame_endArgs2;
			return true;
		}
	}

	public sealed class kickArgs
	{
		public static bool TryParse(object[] wire, out kickArgs dto, out string error)
		{
			error = null;
			kickArgs kickArgs2 = new kickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = kickArgs2;
			return true;
		}
	}

	public sealed class kick_and_logArgs
	{
		public static bool TryParse(object[] wire, out kick_and_logArgs dto, out string error)
		{
			error = null;
			kick_and_logArgs kick_and_logArgs2 = new kick_and_logArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = kick_and_logArgs2;
			return true;
		}
	}

	public sealed class kickclientArgs
	{
		public static bool TryParse(object[] wire, out kickclientArgs dto, out string error)
		{
			error = null;
			kickclientArgs kickclientArgs2 = new kickclientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = kickclientArgs2;
			return true;
		}
	}

	public sealed class killArgs
	{
		public static bool TryParse(object[] wire, out killArgs dto, out string error)
		{
			error = null;
			killArgs killArgs2 = new killArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = killArgs2;
			return true;
		}
	}

	public sealed class LAWN_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out LAWN_RENT_PEDArgs dto, out string error)
		{
			error = null;
			LAWN_RENT_PEDArgs lAWN_RENT_PEDArgs = new LAWN_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lAWN_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class licenses_offerArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out licenses_offerArgs dto, out string error)
		{
			error = null;
			licenses_offerArgs licenses_offerArgs2 = new licenses_offerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			licenses_offerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = licenses_offerArgs2;
			return true;
		}
	}

	public sealed class liftArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out liftArgs dto, out string error)
		{
			error = null;
			liftArgs liftArgs2 = new liftArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			liftArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			liftArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = liftArgs2;
			return true;
		}
	}

	public sealed class linksArgs
	{
		public static bool TryParse(object[] wire, out linksArgs dto, out string error)
		{
			error = null;
			linksArgs linksArgs2 = new linksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = linksArgs2;
			return true;
		}
	}

	public sealed class listed_admin_minArgs
	{
		public static bool TryParse(object[] wire, out listed_admin_minArgs dto, out string error)
		{
			error = null;
			listed_admin_minArgs listed_admin_minArgs2 = new listed_admin_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = listed_admin_minArgs2;
			return true;
		}
	}

	public sealed class loadiplArgs
	{
		public static bool TryParse(object[] wire, out loadiplArgs dto, out string error)
		{
			error = null;
			loadiplArgs loadiplArgs2 = new loadiplArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = loadiplArgs2;
			return true;
		}
	}

	public sealed class loadpropArgs
	{
		public static bool TryParse(object[] wire, out loadpropArgs dto, out string error)
		{
			error = null;
			loadpropArgs loadpropArgs2 = new loadpropArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = loadpropArgs2;
			return true;
		}
	}

	public sealed class loadpropbyintArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out loadpropbyintArgs dto, out string error)
		{
			error = null;
			loadpropbyintArgs loadpropbyintArgs2 = new loadpropbyintArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			loadpropbyintArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			loadpropbyintArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = loadpropbyintArgs2;
			return true;
		}
	}

	public sealed class lockCarPressedArgs
	{
		public static bool TryParse(object[] wire, out lockCarPressedArgs dto, out string error)
		{
			error = null;
			lockCarPressedArgs lockCarPressedArgs2 = new lockCarPressedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lockCarPressedArgs2;
			return true;
		}
	}

	public sealed class LockpickbrokenArgs
	{
		public static bool TryParse(object[] wire, out LockpickbrokenArgs dto, out string error)
		{
			error = null;
			LockpickbrokenArgs lockpickbrokenArgs = new LockpickbrokenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lockpickbrokenArgs;
			return true;
		}
	}

	public sealed class LockpickCanceledArgs
	{
		public static bool TryParse(object[] wire, out LockpickCanceledArgs dto, out string error)
		{
			error = null;
			LockpickCanceledArgs lockpickCanceledArgs = new LockpickCanceledArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lockpickCanceledArgs;
			return true;
		}
	}

	public sealed class LockpickOpenArgs
	{
		public static bool TryParse(object[] wire, out LockpickOpenArgs dto, out string error)
		{
			error = null;
			LockpickOpenArgs lockpickOpenArgs = new LockpickOpenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lockpickOpenArgs;
			return true;
		}
	}

	public sealed class log_onlyArgs
	{
		public static bool TryParse(object[] wire, out log_onlyArgs dto, out string error)
		{
			error = null;
			log_onlyArgs log_onlyArgs2 = new log_onlyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = log_onlyArgs2;
			return true;
		}
	}

	public sealed class logs_CreateUuidRecovery_txtArgs
	{
		public static bool TryParse(object[] wire, out logs_CreateUuidRecovery_txtArgs dto, out string error)
		{
			error = null;
			logs_CreateUuidRecovery_txtArgs logs_CreateUuidRecovery_txtArgs2 = new logs_CreateUuidRecovery_txtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = logs_CreateUuidRecovery_txtArgs2;
			return true;
		}
	}

	public sealed class logs_TacAnticheat_txtArgs
	{
		public static bool TryParse(object[] wire, out logs_TacAnticheat_txtArgs dto, out string error)
		{
			error = null;
			logs_TacAnticheat_txtArgs logs_TacAnticheat_txtArgs2 = new logs_TacAnticheat_txtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = logs_TacAnticheat_txtArgs2;
			return true;
		}
	}

	public sealed class lombardforceexpireArgs
	{
		public static bool TryParse(object[] wire, out lombardforceexpireArgs dto, out string error)
		{
			error = null;
			lombardforceexpireArgs lombardforceexpireArgs2 = new lombardforceexpireArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lombardforceexpireArgs2;
			return true;
		}
	}

	public sealed class lombardlistArgs
	{
		public static bool TryParse(object[] wire, out lombardlistArgs dto, out string error)
		{
			error = null;
			lombardlistArgs lombardlistArgs2 = new lombardlistArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lombardlistArgs2;
			return true;
		}
	}

	public sealed class lombardsetexpireArgs
	{
		public static bool TryParse(object[] wire, out lombardsetexpireArgs dto, out string error)
		{
			error = null;
			lombardsetexpireArgs lombardsetexpireArgs2 = new lombardsetexpireArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lombardsetexpireArgs2;
			return true;
		}
	}

	public sealed class lombardwarnArgs
	{
		public static bool TryParse(object[] wire, out lombardwarnArgs dto, out string error)
		{
			error = null;
			lombardwarnArgs lombardwarnArgs2 = new lombardwarnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lombardwarnArgs2;
			return true;
		}
	}

	public sealed class luckywheelArgs
	{
		public static bool TryParse(object[] wire, out luckywheelArgs dto, out string error)
		{
			error = null;
			luckywheelArgs luckywheelArgs2 = new luckywheelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = luckywheelArgs2;
			return true;
		}
	}

	public sealed class luckyWheelArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out luckyWheelArgs dto, out string error)
		{
			error = null;
			luckyWheelArgs luckyWheelArgs2 = new luckyWheelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			luckyWheelArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = luckyWheelArgs2;
			return true;
		}
	}

	public sealed class luckywheel_finishspinArgs
	{
		public static bool TryParse(object[] wire, out luckywheel_finishspinArgs dto, out string error)
		{
			error = null;
			luckywheel_finishspinArgs luckywheel_finishspinArgs2 = new luckywheel_finishspinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = luckywheel_finishspinArgs2;
			return true;
		}
	}

	public sealed class luckywheel_getCooldownArgs
	{
		public static bool TryParse(object[] wire, out luckywheel_getCooldownArgs dto, out string error)
		{
			error = null;
			luckywheel_getCooldownArgs luckywheel_getCooldownArgs2 = new luckywheel_getCooldownArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = luckywheel_getCooldownArgs2;
			return true;
		}
	}

	public sealed class luckywheel_requestComeArgs
	{
		public static bool TryParse(object[] wire, out luckywheel_requestComeArgs dto, out string error)
		{
			error = null;
			luckywheel_requestComeArgs luckywheel_requestComeArgs2 = new luckywheel_requestComeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = luckywheel_requestComeArgs2;
			return true;
		}
	}

	public sealed class luckywheel_requestSpinArgs
	{
		public static bool TryParse(object[] wire, out luckywheel_requestSpinArgs dto, out string error)
		{
			error = null;
			luckywheel_requestSpinArgs luckywheel_requestSpinArgs2 = new luckywheel_requestSpinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = luckywheel_requestSpinArgs2;
			return true;
		}
	}

	public sealed class LUMBER_ANIM_GENArgs
	{
		public static bool TryParse(object[] wire, out LUMBER_ANIM_GENArgs dto, out string error)
		{
			error = null;
			LUMBER_ANIM_GENArgs lUMBER_ANIM_GENArgs = new LUMBER_ANIM_GENArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lUMBER_ANIM_GENArgs;
			return true;
		}
	}

	public sealed class LUMBER_CHOP_ATArgs
	{
		public static bool TryParse(object[] wire, out LUMBER_CHOP_ATArgs dto, out string error)
		{
			error = null;
			LUMBER_CHOP_ATArgs lUMBER_CHOP_ATArgs = new LUMBER_CHOP_ATArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lUMBER_CHOP_ATArgs;
			return true;
		}
	}

	public sealed class LUMBER_CHOP_STARTArgs
	{
		public static bool TryParse(object[] wire, out LUMBER_CHOP_STARTArgs dto, out string error)
		{
			error = null;
			LUMBER_CHOP_STARTArgs lUMBER_CHOP_STARTArgs = new LUMBER_CHOP_STARTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lUMBER_CHOP_STARTArgs;
			return true;
		}
	}

	public sealed class LUMBER_CHOPSArgs
	{
		public static bool TryParse(object[] wire, out LUMBER_CHOPSArgs dto, out string error)
		{
			error = null;
			LUMBER_CHOPSArgs lUMBER_CHOPSArgs = new LUMBER_CHOPSArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lUMBER_CHOPSArgs;
			return true;
		}
	}

	public sealed class LUMBER_TREEArgs
	{
		public static bool TryParse(object[] wire, out LUMBER_TREEArgs dto, out string error)
		{
			error = null;
			LUMBER_TREEArgs lUMBER_TREEArgs = new LUMBER_TREEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lUMBER_TREEArgs;
			return true;
		}
	}

	public sealed class Lumberjack_ChopHitArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Lumberjack_ChopHitArgs dto, out string error)
		{
			error = null;
			Lumberjack_ChopHitArgs lumberjack_ChopHitArgs = new Lumberjack_ChopHitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			lumberjack_ChopHitArgs.A0 = value;
			dto = lumberjack_ChopHitArgs;
			return true;
		}
	}

	public sealed class Lumberjack_CutTreeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Lumberjack_CutTreeArgs dto, out string error)
		{
			error = null;
			Lumberjack_CutTreeArgs lumberjack_CutTreeArgs = new Lumberjack_CutTreeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			lumberjack_CutTreeArgs.A0 = value;
			dto = lumberjack_CutTreeArgs;
			return true;
		}
	}

	public sealed class Lumberjack_HitTreeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Lumberjack_HitTreeArgs dto, out string error)
		{
			error = null;
			Lumberjack_HitTreeArgs lumberjack_HitTreeArgs = new Lumberjack_HitTreeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			lumberjack_HitTreeArgs.A0 = value;
			dto = lumberjack_HitTreeArgs;
			return true;
		}
	}

	public sealed class Lumberjack_StartAnimCutTreeArgs
	{
		public static bool TryParse(object[] wire, out Lumberjack_StartAnimCutTreeArgs dto, out string error)
		{
			error = null;
			Lumberjack_StartAnimCutTreeArgs lumberjack_StartAnimCutTreeArgs = new Lumberjack_StartAnimCutTreeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = lumberjack_StartAnimCutTreeArgs;
			return true;
		}
	}

	public sealed class Lumberjack_StopCutTreeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Lumberjack_StopCutTreeArgs dto, out string error)
		{
			error = null;
			Lumberjack_StopCutTreeArgs lumberjack_StopCutTreeArgs = new Lumberjack_StopCutTreeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			lumberjack_StopCutTreeArgs.A0 = value;
			dto = lumberjack_StopCutTreeArgs;
			return true;
		}
	}

	public sealed class Lumberjack_TakeTimberArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Lumberjack_TakeTimberArgs dto, out string error)
		{
			error = null;
			Lumberjack_TakeTimberArgs lumberjack_TakeTimberArgs = new Lumberjack_TakeTimberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			lumberjack_TakeTimberArgs.A0 = value;
			dto = lumberjack_TakeTimberArgs;
			return true;
		}
	}

	public sealed class macro_executeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out macro_executeArgs dto, out string error)
		{
			error = null;
			macro_executeArgs macro_executeArgs2 = new macro_executeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			macro_executeArgs2.A0 = value;
			dto = macro_executeArgs2;
			return true;
		}
	}

	public sealed class macro_flagsArgs
	{
		public static bool TryParse(object[] wire, out macro_flagsArgs dto, out string error)
		{
			error = null;
			macro_flagsArgs macro_flagsArgs2 = new macro_flagsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = macro_flagsArgs2;
			return true;
		}
	}

	public sealed class macro_saveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out macro_saveArgs dto, out string error)
		{
			error = null;
			macro_saveArgs macro_saveArgs2 = new macro_saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			macro_saveArgs2.A0 = value;
			dto = macro_saveArgs2;
			return true;
		}
	}

	public sealed class mafia_createLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public static bool TryParse(object[] wire, out mafia_createLobby_clientArgs dto, out string error)
		{
			error = null;
			mafia_createLobby_clientArgs mafia_createLobby_clientArgs2 = new mafia_createLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			mafia_createLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			mafia_createLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			mafia_createLobby_clientArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			mafia_createLobby_clientArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			dto = mafia_createLobby_clientArgs2;
			return true;
		}
	}

	public sealed class mafia_createLobby_serverArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out mafia_createLobby_serverArgs dto, out string error)
		{
			error = null;
			mafia_createLobby_serverArgs mafia_createLobby_serverArgs2 = new mafia_createLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			mafia_createLobby_serverArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			mafia_createLobby_serverArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			mafia_createLobby_serverArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			mafia_createLobby_serverArgs2.A3 = value4;
			dto = mafia_createLobby_serverArgs2;
			return true;
		}
	}

	public sealed class mafia_joinLobby_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out mafia_joinLobby_clientArgs dto, out string error)
		{
			error = null;
			mafia_joinLobby_clientArgs mafia_joinLobby_clientArgs2 = new mafia_joinLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			mafia_joinLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = mafia_joinLobby_clientArgs2;
			return true;
		}
	}

	public sealed class mafia_joinLobby_serverArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out mafia_joinLobby_serverArgs dto, out string error)
		{
			error = null;
			mafia_joinLobby_serverArgs mafia_joinLobby_serverArgs2 = new mafia_joinLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			mafia_joinLobby_serverArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			mafia_joinLobby_serverArgs2.A1 = value2;
			dto = mafia_joinLobby_serverArgs2;
			return true;
		}
	}

	public sealed class mafia_joinPrivateLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out mafia_joinPrivateLobby_clientArgs dto, out string error)
		{
			error = null;
			mafia_joinPrivateLobby_clientArgs mafia_joinPrivateLobby_clientArgs2 = new mafia_joinPrivateLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			mafia_joinPrivateLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			mafia_joinPrivateLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = mafia_joinPrivateLobby_clientArgs2;
			return true;
		}
	}

	public sealed class mafiamisArgs
	{
		public static bool TryParse(object[] wire, out mafiamisArgs dto, out string error)
		{
			error = null;
			mafiamisArgs mafiamisArgs2 = new mafiamisArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mafiamisArgs2;
			return true;
		}
	}

	public sealed class MafiaUpdateServerPlayersInLobbyMenuListArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out MafiaUpdateServerPlayersInLobbyMenuListArgs dto, out string error)
		{
			error = null;
			MafiaUpdateServerPlayersInLobbyMenuListArgs mafiaUpdateServerPlayersInLobbyMenuListArgs = new MafiaUpdateServerPlayersInLobbyMenuListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			mafiaUpdateServerPlayersInLobbyMenuListArgs.A0 = value;
			dto = mafiaUpdateServerPlayersInLobbyMenuListArgs;
			return true;
		}
	}

	public sealed class MarkAddedArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out MarkAddedArgs dto, out string error)
		{
			error = null;
			MarkAddedArgs markAddedArgs = new MarkAddedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			markAddedArgs.A0 = value;
			dto = markAddedArgs;
			return true;
		}
	}

	public sealed class marketplace_panelArgs
	{
		public static bool TryParse(object[] wire, out marketplace_panelArgs dto, out string error)
		{
			error = null;
			marketplace_panelArgs marketplace_panelArgs2 = new marketplace_panelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = marketplace_panelArgs2;
			return true;
		}
	}

	public sealed class matsLArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out matsLArgs dto, out string error)
		{
			error = null;
			matsLArgs matsLArgs2 = new matsLArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			matsLArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = matsLArgs2;
			return true;
		}
	}

	public sealed class matsUArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out matsUArgs dto, out string error)
		{
			error = null;
			matsUArgs matsUArgs2 = new matsUArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			matsUArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = matsUArgs2;
			return true;
		}
	}

	public sealed class MatWarDropChangeLockStatusArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out MatWarDropChangeLockStatusArgs dto, out string error)
		{
			error = null;
			MatWarDropChangeLockStatusArgs matWarDropChangeLockStatusArgs = new MatWarDropChangeLockStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			matWarDropChangeLockStatusArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			matWarDropChangeLockStatusArgs.A1 = value2;
			dto = matWarDropChangeLockStatusArgs;
			return true;
		}
	}

	public sealed class mavrshopArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out mavrshopArgs dto, out string error)
		{
			error = null;
			mavrshopArgs mavrshopArgs2 = new mavrshopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			mavrshopArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = mavrshopArgs2;
			return true;
		}
	}

	public sealed class MECHANIC_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out MECHANIC_RENT_PEDArgs dto, out string error)
		{
			error = null;
			MECHANIC_RENT_PEDArgs mECHANIC_RENT_PEDArgs = new MECHANIC_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mECHANIC_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class medialistArgs
	{
		public static bool TryParse(object[] wire, out medialistArgs dto, out string error)
		{
			error = null;
			medialistArgs medialistArgs2 = new medialistArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = medialistArgs2;
			return true;
		}
	}

	public sealed class menu_alcoArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out menu_alcoArgs dto, out string error)
		{
			error = null;
			menu_alcoArgs menu_alcoArgs2 = new menu_alcoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			menu_alcoArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			menu_alcoArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			menu_alcoArgs2.A2 = value3;
			dto = menu_alcoArgs2;
			return true;
		}
	}

	public sealed class metalworking_cancelArgs
	{
		public static bool TryParse(object[] wire, out metalworking_cancelArgs dto, out string error)
		{
			error = null;
			metalworking_cancelArgs metalworking_cancelArgs2 = new metalworking_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = metalworking_cancelArgs2;
			return true;
		}
	}

	public sealed class metalworking_finishArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out metalworking_finishArgs dto, out string error)
		{
			error = null;
			metalworking_finishArgs metalworking_finishArgs2 = new metalworking_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			metalworking_finishArgs2.A0 = value;
			dto = metalworking_finishArgs2;
			return true;
		}
	}

	public sealed class metpArgs
	{
		public static bool TryParse(object[] wire, out metpArgs dto, out string error)
		{
			error = null;
			metpArgs metpArgs2 = new metpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = metpArgs2;
			return true;
		}
	}

	public sealed class metpcarArgs
	{
		public static bool TryParse(object[] wire, out metpcarArgs dto, out string error)
		{
			error = null;
			metpcarArgs metpcarArgs2 = new metpcarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = metpcarArgs2;
			return true;
		}
	}

	public sealed class metro_clearArgs
	{
		public static bool TryParse(object[] wire, out metro_clearArgs dto, out string error)
		{
			error = null;
			metro_clearArgs metro_clearArgs2 = new metro_clearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = metro_clearArgs2;
			return true;
		}
	}

	public sealed class metro_server_buyTicketArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out metro_server_buyTicketArgs dto, out string error)
		{
			error = null;
			metro_server_buyTicketArgs metro_server_buyTicketArgs2 = new metro_server_buyTicketArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			metro_server_buyTicketArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			metro_server_buyTicketArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			metro_server_buyTicketArgs2.A2 = value3;
			dto = metro_server_buyTicketArgs2;
			return true;
		}
	}

	public sealed class metro_server_exitArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out metro_server_exitArgs dto, out string error)
		{
			error = null;
			metro_server_exitArgs metro_server_exitArgs2 = new metro_server_exitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			metro_server_exitArgs2.A0 = value;
			dto = metro_server_exitArgs2;
			return true;
		}
	}

	public sealed class metroEnterArgs
	{
		public static bool TryParse(object[] wire, out metroEnterArgs dto, out string error)
		{
			error = null;
			metroEnterArgs metroEnterArgs2 = new metroEnterArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = metroEnterArgs2;
			return true;
		}
	}

	public sealed class mlr_grantArgs
	{
		public static bool TryParse(object[] wire, out mlr_grantArgs dto, out string error)
		{
			error = null;
			mlr_grantArgs mlr_grantArgs2 = new mlr_grantArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mlr_grantArgs2;
			return true;
		}
	}

	public sealed class mlr_resetArgs
	{
		public static bool TryParse(object[] wire, out mlr_resetArgs dto, out string error)
		{
			error = null;
			mlr_resetArgs mlr_resetArgs2 = new mlr_resetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mlr_resetArgs2;
			return true;
		}
	}

	public sealed class mlr_setlastArgs
	{
		public static bool TryParse(object[] wire, out mlr_setlastArgs dto, out string error)
		{
			error = null;
			mlr_setlastArgs mlr_setlastArgs2 = new mlr_setlastArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mlr_setlastArgs2;
			return true;
		}
	}

	public sealed class mlr_statusArgs
	{
		public static bool TryParse(object[] wire, out mlr_statusArgs dto, out string error)
		{
			error = null;
			mlr_statusArgs mlr_statusArgs2 = new mlr_statusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mlr_statusArgs2;
			return true;
		}
	}

	public sealed class MoneyMultiplierArgs
	{
		public static bool TryParse(object[] wire, out MoneyMultiplierArgs dto, out string error)
		{
			error = null;
			MoneyMultiplierArgs moneyMultiplierArgs = new MoneyMultiplierArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = moneyMultiplierArgs;
			return true;
		}
	}

	public sealed class mparArgs
	{
		public static bool TryParse(object[] wire, out mparArgs dto, out string error)
		{
			error = null;
			mparArgs mparArgs2 = new mparArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mparArgs2;
			return true;
		}
	}

	public sealed class mphpArgs
	{
		public static bool TryParse(object[] wire, out mphpArgs dto, out string error)
		{
			error = null;
			mphpArgs mphpArgs2 = new mphpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mphpArgs2;
			return true;
		}
	}

	public sealed class mpkickArgs
	{
		public static bool TryParse(object[] wire, out mpkickArgs dto, out string error)
		{
			error = null;
			mpkickArgs mpkickArgs2 = new mpkickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpkickArgs2;
			return true;
		}
	}

	public sealed class mpoArgs
	{
		public static bool TryParse(object[] wire, out mpoArgs dto, out string error)
		{
			error = null;
			mpoArgs mpoArgs2 = new mpoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpoArgs2;
			return true;
		}
	}

	public sealed class mpplayersArgs
	{
		public static bool TryParse(object[] wire, out mpplayersArgs dto, out string error)
		{
			error = null;
			mpplayersArgs mpplayersArgs2 = new mpplayersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpplayersArgs2;
			return true;
		}
	}

	public sealed class mpposArgs
	{
		public static bool TryParse(object[] wire, out mpposArgs dto, out string error)
		{
			error = null;
			mpposArgs mpposArgs2 = new mpposArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpposArgs2;
			return true;
		}
	}

	public sealed class mprewardArgs
	{
		public static bool TryParse(object[] wire, out mprewardArgs dto, out string error)
		{
			error = null;
			mprewardArgs mprewardArgs2 = new mprewardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mprewardArgs2;
			return true;
		}
	}

	public sealed class mpskinArgs
	{
		public static bool TryParse(object[] wire, out mpskinArgs dto, out string error)
		{
			error = null;
			mpskinArgs mpskinArgs2 = new mpskinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpskinArgs2;
			return true;
		}
	}

	public sealed class mpskinsArgs
	{
		public static bool TryParse(object[] wire, out mpskinsArgs dto, out string error)
		{
			error = null;
			mpskinsArgs mpskinsArgs2 = new mpskinsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpskinsArgs2;
			return true;
		}
	}

	public sealed class mpsreconcileArgs
	{
		public static bool TryParse(object[] wire, out mpsreconcileArgs dto, out string error)
		{
			error = null;
			mpsreconcileArgs mpsreconcileArgs2 = new mpsreconcileArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpsreconcileArgs2;
			return true;
		}
	}

	public sealed class mpvehArgs
	{
		public static bool TryParse(object[] wire, out mpvehArgs dto, out string error)
		{
			error = null;
			mpvehArgs mpvehArgs2 = new mpvehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mpvehArgs2;
			return true;
		}
	}

	public sealed class msgArgs
	{
		public static bool TryParse(object[] wire, out msgArgs dto, out string error)
		{
			error = null;
			msgArgs msgArgs2 = new msgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = msgArgs2;
			return true;
		}
	}

	public sealed class muteArgs
	{
		public static bool TryParse(object[] wire, out muteArgs dto, out string error)
		{
			error = null;
			muteArgs muteArgs2 = new muteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = muteArgs2;
			return true;
		}
	}

	public sealed class mutedArgs
	{
		public static bool TryParse(object[] wire, out mutedArgs dto, out string error)
		{
			error = null;
			mutedArgs mutedArgs2 = new mutedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = mutedArgs2;
			return true;
		}
	}

	public sealed class myposArgs
	{
		public static bool TryParse(object[] wire, out myposArgs dto, out string error)
		{
			error = null;
			myposArgs myposArgs2 = new myposArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = myposArgs2;
			return true;
		}
	}

	public sealed class nalogArgs
	{
		public static bool TryParse(object[] wire, out nalogArgs dto, out string error)
		{
			error = null;
			nalogArgs nalogArgs2 = new nalogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = nalogArgs2;
			return true;
		}
	}

	public sealed class needsArgs
	{
		public static bool TryParse(object[] wire, out needsArgs dto, out string error)
		{
			error = null;
			needsArgs needsArgs2 = new needsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = needsArgs2;
			return true;
		}
	}

	public sealed class NeptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs
	{
		public static bool TryParse(object[] wire, out NeptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs dto, out string error)
		{
			error = null;
			NeptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs neptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs = new NeptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = neptuneEvo_Events_Data_pvp_weapon_damage_jsonArgs;
			return true;
		}
	}

	public sealed class newsimcardArgs
	{
		public static bool TryParse(object[] wire, out newsimcardArgs dto, out string error)
		{
			error = null;
			newsimcardArgs newsimcardArgs2 = new newsimcardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = newsimcardArgs2;
			return true;
		}
	}

	public sealed class nhistoryArgs
	{
		public static bool TryParse(object[] wire, out nhistoryArgs dto, out string error)
		{
			error = null;
			nhistoryArgs nhistoryArgs2 = new nhistoryArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = nhistoryArgs2;
			return true;
		}
	}

	public sealed class notifyClearArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out notifyClearArgs dto, out string error)
		{
			error = null;
			notifyClearArgs notifyClearArgs2 = new notifyClearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			notifyClearArgs2.A0 = value;
			dto = notifyClearArgs2;
			return true;
		}
	}

	public sealed class objecteditor_gizmo_finishArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out objecteditor_gizmo_finishArgs dto, out string error)
		{
			error = null;
			objecteditor_gizmo_finishArgs objecteditor_gizmo_finishArgs2 = new objecteditor_gizmo_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			objecteditor_gizmo_finishArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			objecteditor_gizmo_finishArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			objecteditor_gizmo_finishArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = objecteditor_gizmo_finishArgs2;
			return true;
		}
	}

	public sealed class objecteditor_gizmo_startArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out objecteditor_gizmo_startArgs dto, out string error)
		{
			error = null;
			objecteditor_gizmo_startArgs objecteditor_gizmo_startArgs2 = new objecteditor_gizmo_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			objecteditor_gizmo_startArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = objecteditor_gizmo_startArgs2;
			return true;
		}
	}

	public sealed class objectStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out objectStreamInArgs dto, out string error)
		{
			error = null;
			objectStreamInArgs objectStreamInArgs2 = new objectStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			objectStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = objectStreamInArgs2;
			return true;
		}
	}

	public sealed class objectStreamOutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out objectStreamOutArgs dto, out string error)
		{
			error = null;
			objectStreamOutArgs objectStreamOutArgs2 = new objectStreamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			objectStreamOutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = objectStreamOutArgs2;
			return true;
		}
	}

	public sealed class OffAnimArgs
	{
		public static bool TryParse(object[] wire, out OffAnimArgs dto, out string error)
		{
			error = null;
			OffAnimArgs offAnimArgs = new OffAnimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offAnimArgs;
			return true;
		}
	}

	public sealed class offarankArgs
	{
		public static bool TryParse(object[] wire, out offarankArgs dto, out string error)
		{
			error = null;
			offarankArgs offarankArgs2 = new offarankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offarankArgs2;
			return true;
		}
	}

	public sealed class offbanArgs
	{
		public static bool TryParse(object[] wire, out offbanArgs dto, out string error)
		{
			error = null;
			offbanArgs offbanArgs2 = new offbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offbanArgs2;
			return true;
		}
	}

	public sealed class offcheckinvArgs
	{
		public static bool TryParse(object[] wire, out offcheckinvArgs dto, out string error)
		{
			error = null;
			offcheckinvArgs offcheckinvArgs2 = new offcheckinvArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offcheckinvArgs2;
			return true;
		}
	}

	public sealed class offcrclearArgs
	{
		public static bool TryParse(object[] wire, out offcrclearArgs dto, out string error)
		{
			error = null;
			offcrclearArgs offcrclearArgs2 = new offcrclearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offcrclearArgs2;
			return true;
		}
	}

	public sealed class offcrimebanArgs
	{
		public static bool TryParse(object[] wire, out offcrimebanArgs dto, out string error)
		{
			error = null;
			offcrimebanArgs offcrimebanArgs2 = new offcrimebanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offcrimebanArgs2;
			return true;
		}
	}

	public sealed class offdeladminArgs
	{
		public static bool TryParse(object[] wire, out offdeladminArgs dto, out string error)
		{
			error = null;
			offdeladminArgs offdeladminArgs2 = new offdeladminArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offdeladminArgs2;
			return true;
		}
	}

	public sealed class offdelfracArgs
	{
		public static bool TryParse(object[] wire, out offdelfracArgs dto, out string error)
		{
			error = null;
			offdelfracArgs offdelfracArgs2 = new offdelfracArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offdelfracArgs2;
			return true;
		}
	}

	public sealed class offdelleaderArgs
	{
		public static bool TryParse(object[] wire, out offdelleaderArgs dto, out string error)
		{
			error = null;
			offdelleaderArgs offdelleaderArgs2 = new offdelleaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offdelleaderArgs2;
			return true;
		}
	}

	public sealed class offdelmilitaryticketArgs
	{
		public static bool TryParse(object[] wire, out offdelmilitaryticketArgs dto, out string error)
		{
			error = null;
			offdelmilitaryticketArgs offdelmilitaryticketArgs2 = new offdelmilitaryticketArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offdelmilitaryticketArgs2;
			return true;
		}
	}

	public sealed class offgivemoneyArgs
	{
		public static bool TryParse(object[] wire, out offgivemoneyArgs dto, out string error)
		{
			error = null;
			offgivemoneyArgs offgivemoneyArgs2 = new offgivemoneyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offgivemoneyArgs2;
			return true;
		}
	}

	public sealed class offgiverubleArgs
	{
		public static bool TryParse(object[] wire, out offgiverubleArgs dto, out string error)
		{
			error = null;
			offgiverubleArgs offgiverubleArgs2 = new offgiverubleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offgiverubleArgs2;
			return true;
		}
	}

	public sealed class offgivetcoinsArgs
	{
		public static bool TryParse(object[] wire, out offgivetcoinsArgs dto, out string error)
		{
			error = null;
			offgivetcoinsArgs offgivetcoinsArgs2 = new offgivetcoinsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offgivetcoinsArgs2;
			return true;
		}
	}

	public sealed class offgivevipArgs
	{
		public static bool TryParse(object[] wire, out offgivevipArgs dto, out string error)
		{
			error = null;
			offgivevipArgs offgivevipArgs2 = new offgivevipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offgivevipArgs2;
			return true;
		}
	}

	public sealed class offgunbanArgs
	{
		public static bool TryParse(object[] wire, out offgunbanArgs dto, out string error)
		{
			error = null;
			offgunbanArgs offgunbanArgs2 = new offgunbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offgunbanArgs2;
			return true;
		}
	}

	public sealed class offhardbanArgs
	{
		public static bool TryParse(object[] wire, out offhardbanArgs dto, out string error)
		{
			error = null;
			offhardbanArgs offhardbanArgs2 = new offhardbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offhardbanArgs2;
			return true;
		}
	}

	public sealed class offjailArgs
	{
		public static bool TryParse(object[] wire, out offjailArgs dto, out string error)
		{
			error = null;
			offjailArgs offjailArgs2 = new offjailArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offjailArgs2;
			return true;
		}
	}

	public sealed class offmuteArgs
	{
		public static bool TryParse(object[] wire, out offmuteArgs dto, out string error)
		{
			error = null;
			offmuteArgs offmuteArgs2 = new offmuteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offmuteArgs2;
			return true;
		}
	}

	public sealed class offsetanameArgs
	{
		public static bool TryParse(object[] wire, out offsetanameArgs dto, out string error)
		{
			error = null;
			offsetanameArgs offsetanameArgs2 = new offsetanameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offsetanameArgs2;
			return true;
		}
	}

	public sealed class offstatsArgs
	{
		public static bool TryParse(object[] wire, out offstatsArgs dto, out string error)
		{
			error = null;
			offstatsArgs offstatsArgs2 = new offstatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offstatsArgs2;
			return true;
		}
	}

	public sealed class offtakecamArgs
	{
		public static bool TryParse(object[] wire, out offtakecamArgs dto, out string error)
		{
			error = null;
			offtakecamArgs offtakecamArgs2 = new offtakecamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offtakecamArgs2;
			return true;
		}
	}

	public sealed class offuncrimebanArgs
	{
		public static bool TryParse(object[] wire, out offuncrimebanArgs dto, out string error)
		{
			error = null;
			offuncrimebanArgs offuncrimebanArgs2 = new offuncrimebanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offuncrimebanArgs2;
			return true;
		}
	}

	public sealed class offungunbanArgs
	{
		public static bool TryParse(object[] wire, out offungunbanArgs dto, out string error)
		{
			error = null;
			offungunbanArgs offungunbanArgs2 = new offungunbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offungunbanArgs2;
			return true;
		}
	}

	public sealed class offunjailArgs
	{
		public static bool TryParse(object[] wire, out offunjailArgs dto, out string error)
		{
			error = null;
			offunjailArgs offunjailArgs2 = new offunjailArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offunjailArgs2;
			return true;
		}
	}

	public sealed class offunmuteArgs
	{
		public static bool TryParse(object[] wire, out offunmuteArgs dto, out string error)
		{
			error = null;
			offunmuteArgs offunmuteArgs2 = new offunmuteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offunmuteArgs2;
			return true;
		}
	}

	public sealed class offunwarnArgs
	{
		public static bool TryParse(object[] wire, out offunwarnArgs dto, out string error)
		{
			error = null;
			offunwarnArgs offunwarnArgs2 = new offunwarnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offunwarnArgs2;
			return true;
		}
	}

	public sealed class offwarnArgs
	{
		public static bool TryParse(object[] wire, out offwarnArgs dto, out string error)
		{
			error = null;
			offwarnArgs offwarnArgs2 = new offwarnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = offwarnArgs2;
			return true;
		}
	}

	public sealed class openContainerArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out openContainerArgs dto, out string error)
		{
			error = null;
			openContainerArgs openContainerArgs2 = new openContainerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			openContainerArgs2.A0 = value;
			dto = openContainerArgs2;
			return true;
		}
	}

	public sealed class openCopCarMenuArgs
	{
		public static bool TryParse(object[] wire, out openCopCarMenuArgs dto, out string error)
		{
			error = null;
			openCopCarMenuArgs openCopCarMenuArgs2 = new openCopCarMenuArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = openCopCarMenuArgs2;
			return true;
		}
	}

	public sealed class openWeaponStockArgs
	{
		public static bool TryParse(object[] wire, out openWeaponStockArgs dto, out string error)
		{
			error = null;
			openWeaponStockArgs openWeaponStockArgs2 = new openWeaponStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = openWeaponStockArgs2;
			return true;
		}
	}

	public sealed class oSelectedArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out oSelectedArgs dto, out string error)
		{
			error = null;
			oSelectedArgs oSelectedArgs2 = new oSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			oSelectedArgs2.A0 = value;
			dto = oSelectedArgs2;
			return true;
		}
	}

	public sealed class outgoingDamageArgs
	{
		public static bool TryParse(object[] wire, out outgoingDamageArgs dto, out string error)
		{
			error = null;
			outgoingDamageArgs outgoingDamageArgs2 = new outgoingDamageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = outgoingDamageArgs2;
			return true;
		}
	}

	public sealed class outGreenZoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out outGreenZoneArgs dto, out string error)
		{
			error = null;
			outGreenZoneArgs outGreenZoneArgs2 = new outGreenZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			outGreenZoneArgs2.A0 = value;
			dto = outGreenZoneArgs2;
			return true;
		}
	}

	public sealed class outSniperSafeZoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out outSniperSafeZoneArgs dto, out string error)
		{
			error = null;
			outSniperSafeZoneArgs outSniperSafeZoneArgs2 = new outSniperSafeZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			outSniperSafeZoneArgs2.A0 = value;
			dto = outSniperSafeZoneArgs2;
			return true;
		}
	}

	public sealed class pairedAnimationsArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out pairedAnimationsArgs dto, out string error)
		{
			error = null;
			pairedAnimationsArgs pairedAnimationsArgs2 = new pairedAnimationsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pairedAnimationsArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			pairedAnimationsArgs2.A1 = value;
			dto = pairedAnimationsArgs2;
			return true;
		}
	}

	public sealed class passport_offerArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out passport_offerArgs dto, out string error)
		{
			error = null;
			passport_offerArgs passport_offerArgs2 = new passport_offerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			passport_offerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = passport_offerArgs2;
			return true;
		}
	}

	public sealed class pedStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out pedStreamInArgs dto, out string error)
		{
			error = null;
			pedStreamInArgs pedStreamInArgs2 = new pedStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pedStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = pedStreamInArgs2;
			return true;
		}
	}

	public sealed class pedStreamOutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out pedStreamOutArgs dto, out string error)
		{
			error = null;
			pedStreamOutArgs pedStreamOutArgs2 = new pedStreamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pedStreamOutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = pedStreamOutArgs2;
			return true;
		}
	}

	public sealed class petrolArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out petrolArgs dto, out string error)
		{
			error = null;
			petrolArgs petrolArgs2 = new petrolArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			petrolArgs2.A0 = value;
			dto = petrolArgs2;
			return true;
		}
	}

	public sealed class petshopBuyArgs
	{
		public static bool TryParse(object[] wire, out petshopBuyArgs dto, out string error)
		{
			error = null;
			petshopBuyArgs petshopBuyArgs2 = new petshopBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = petshopBuyArgs2;
			return true;
		}
	}

	public sealed class petshopCancelArgs
	{
		public static bool TryParse(object[] wire, out petshopCancelArgs dto, out string error)
		{
			error = null;
			petshopCancelArgs petshopCancelArgs2 = new petshopCancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = petshopCancelArgs2;
			return true;
		}
	}

	public sealed class play_sound_allArgs
	{
		public static bool TryParse(object[] wire, out play_sound_allArgs dto, out string error)
		{
			error = null;
			play_sound_allArgs play_sound_allArgs2 = new play_sound_allArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = play_sound_allArgs2;
			return true;
		}
	}

	public sealed class player_heavyArgs
	{
		public static bool TryParse(object[] wire, out player_heavyArgs dto, out string error)
		{
			error = null;
			player_heavyArgs player_heavyArgs2 = new player_heavyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = player_heavyArgs2;
			return true;
		}
	}

	public sealed class player_lightArgs
	{
		public static bool TryParse(object[] wire, out player_lightArgs dto, out string error)
		{
			error = null;
			player_lightArgs player_lightArgs2 = new player_lightArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = player_lightArgs2;
			return true;
		}
	}

	public sealed class playerDeathArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out playerDeathArgs dto, out string error)
		{
			error = null;
			playerDeathArgs playerDeathArgs2 = new playerDeathArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerDeathArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			playerDeathArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			playerDeathArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = playerDeathArgs2;
			return true;
		}
	}

	public sealed class playerEnterColshapeArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerEnterColshapeArgs dto, out string error)
		{
			error = null;
			playerEnterColshapeArgs playerEnterColshapeArgs2 = new playerEnterColshapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerEnterColshapeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerEnterColshapeArgs2;
			return true;
		}
	}

	public sealed class PlayerEnteredMineShapeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out PlayerEnteredMineShapeArgs dto, out string error)
		{
			error = null;
			PlayerEnteredMineShapeArgs playerEnteredMineShapeArgs = new PlayerEnteredMineShapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			playerEnteredMineShapeArgs.A0 = value;
			dto = playerEnteredMineShapeArgs;
			return true;
		}
	}

	public sealed class playerEnterPolygonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerEnterPolygonArgs dto, out string error)
		{
			error = null;
			playerEnterPolygonArgs playerEnterPolygonArgs2 = new playerEnterPolygonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerEnterPolygonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerEnterPolygonArgs2;
			return true;
		}
	}

	public sealed class playerEnterVehicleArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out playerEnterVehicleArgs dto, out string error)
		{
			error = null;
			playerEnterVehicleArgs playerEnterVehicleArgs2 = new playerEnterVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerEnterVehicleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			playerEnterVehicleArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = playerEnterVehicleArgs2;
			return true;
		}
	}

	public sealed class playerExitColshapeArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerExitColshapeArgs dto, out string error)
		{
			error = null;
			playerExitColshapeArgs playerExitColshapeArgs2 = new playerExitColshapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerExitColshapeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerExitColshapeArgs2;
			return true;
		}
	}

	public sealed class playerExitVehicleArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerExitVehicleArgs dto, out string error)
		{
			error = null;
			playerExitVehicleArgs playerExitVehicleArgs2 = new playerExitVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerExitVehicleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerExitVehicleArgs2;
			return true;
		}
	}

	public sealed class PlayerFinishedMiningArgs
	{
		public static bool TryParse(object[] wire, out PlayerFinishedMiningArgs dto, out string error)
		{
			error = null;
			PlayerFinishedMiningArgs playerFinishedMiningArgs = new PlayerFinishedMiningArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerFinishedMiningArgs;
			return true;
		}
	}

	public sealed class playerLeavePolygonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerLeavePolygonArgs dto, out string error)
		{
			error = null;
			playerLeavePolygonArgs playerLeavePolygonArgs2 = new playerLeavePolygonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerLeavePolygonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerLeavePolygonArgs2;
			return true;
		}
	}

	public sealed class playerLeaveVehicleArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerLeaveVehicleArgs dto, out string error)
		{
			error = null;
			playerLeaveVehicleArgs playerLeaveVehicleArgs2 = new playerLeaveVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerLeaveVehicleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerLeaveVehicleArgs2;
			return true;
		}
	}

	public sealed class PlayerMinedGovResourcesArgs
	{
		public static bool TryParse(object[] wire, out PlayerMinedGovResourcesArgs dto, out string error)
		{
			error = null;
			PlayerMinedGovResourcesArgs playerMinedGovResourcesArgs = new PlayerMinedGovResourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerMinedGovResourcesArgs;
			return true;
		}
	}

	public sealed class PlayerMinedResourcesArgs
	{
		public static bool TryParse(object[] wire, out PlayerMinedResourcesArgs dto, out string error)
		{
			error = null;
			PlayerMinedResourcesArgs playerMinedResourcesArgs = new PlayerMinedResourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerMinedResourcesArgs;
			return true;
		}
	}

	public sealed class playerPressCuffButArgs
	{
		public static bool TryParse(object[] wire, out playerPressCuffButArgs dto, out string error)
		{
			error = null;
			playerPressCuffButArgs playerPressCuffButArgs2 = new playerPressCuffButArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerPressCuffButArgs2;
			return true;
		}
	}

	public sealed class playerPressFollowButArgs
	{
		public static bool TryParse(object[] wire, out playerPressFollowButArgs dto, out string error)
		{
			error = null;
			playerPressFollowButArgs playerPressFollowButArgs2 = new playerPressFollowButArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerPressFollowButArgs2;
			return true;
		}
	}

	public sealed class PlayerPutGovResourcesArgs
	{
		public static bool TryParse(object[] wire, out PlayerPutGovResourcesArgs dto, out string error)
		{
			error = null;
			PlayerPutGovResourcesArgs playerPutGovResourcesArgs = new PlayerPutGovResourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerPutGovResourcesArgs;
			return true;
		}
	}

	public sealed class playerQuitArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerQuitArgs dto, out string error)
		{
			error = null;
			playerQuitArgs playerQuitArgs2 = new playerQuitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerQuitArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerQuitArgs2;
			return true;
		}
	}

	public sealed class playerReadyArgs
	{
		public static bool TryParse(object[] wire, out playerReadyArgs dto, out string error)
		{
			error = null;
			playerReadyArgs playerReadyArgs2 = new playerReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerReadyArgs2;
			return true;
		}
	}

	public sealed class playerreport_list_jsonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerreport_list_jsonArgs dto, out string error)
		{
			error = null;
			playerreport_list_jsonArgs playerreport_list_jsonArgs2 = new playerreport_list_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerreport_list_jsonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerreport_list_jsonArgs2;
			return true;
		}
	}

	public sealed class playerreportappendArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerreportappendArgs dto, out string error)
		{
			error = null;
			playerreportappendArgs playerreportappendArgs2 = new playerreportappendArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerreportappendArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerreportappendArgs2;
			return true;
		}
	}

	public sealed class playerreportappendimageArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerreportappendimageArgs dto, out string error)
		{
			error = null;
			playerreportappendimageArgs playerreportappendimageArgs2 = new playerreportappendimageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerreportappendimageArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerreportappendimageArgs2;
			return true;
		}
	}

	public sealed class playerResurrectArgs
	{
		public static bool TryParse(object[] wire, out playerResurrectArgs dto, out string error)
		{
			error = null;
			playerResurrectArgs playerResurrectArgs2 = new playerResurrectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerResurrectArgs2;
			return true;
		}
	}

	public sealed class playerRuleTriggeredArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out playerRuleTriggeredArgs dto, out string error)
		{
			error = null;
			playerRuleTriggeredArgs playerRuleTriggeredArgs2 = new playerRuleTriggeredArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerRuleTriggeredArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			playerRuleTriggeredArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = playerRuleTriggeredArgs2;
			return true;
		}
	}

	public sealed class PlayerSellFishArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out PlayerSellFishArgs dto, out string error)
		{
			error = null;
			PlayerSellFishArgs playerSellFishArgs = new PlayerSellFishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			playerSellFishArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			playerSellFishArgs.A1 = value2;
			dto = playerSellFishArgs;
			return true;
		}
	}

	public sealed class PlayerSellOresArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out PlayerSellOresArgs dto, out string error)
		{
			error = null;
			PlayerSellOresArgs playerSellOresArgs = new PlayerSellOresArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			playerSellOresArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			playerSellOresArgs.A1 = value2;
			dto = playerSellOresArgs;
			return true;
		}
	}

	public sealed class PlayerSellStockResourcesArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out PlayerSellStockResourcesArgs dto, out string error)
		{
			error = null;
			PlayerSellStockResourcesArgs playerSellStockResourcesArgs = new PlayerSellStockResourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			playerSellStockResourcesArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			playerSellStockResourcesArgs.A1 = value2;
			dto = playerSellStockResourcesArgs;
			return true;
		}
	}

	public sealed class PlayerSellTreesArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out PlayerSellTreesArgs dto, out string error)
		{
			error = null;
			PlayerSellTreesArgs playerSellTreesArgs = new PlayerSellTreesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			playerSellTreesArgs.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			playerSellTreesArgs.A1 = value2;
			dto = playerSellTreesArgs;
			return true;
		}
	}

	public sealed class PlayersOnline_FpsArgs
	{
		public static bool TryParse(object[] wire, out PlayersOnline_FpsArgs dto, out string error)
		{
			error = null;
			PlayersOnline_FpsArgs playersOnline_FpsArgs = new PlayersOnline_FpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playersOnline_FpsArgs;
			return true;
		}
	}

	public sealed class PlayersOnline_ViewAtArgs
	{
		public static bool TryParse(object[] wire, out PlayersOnline_ViewAtArgs dto, out string error)
		{
			error = null;
			PlayersOnline_ViewAtArgs playersOnline_ViewAtArgs = new PlayersOnline_ViewAtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playersOnline_ViewAtArgs;
			return true;
		}
	}

	public sealed class PlayersOnline_ViewHeadingArgs
	{
		public static bool TryParse(object[] wire, out PlayersOnline_ViewHeadingArgs dto, out string error)
		{
			error = null;
			PlayersOnline_ViewHeadingArgs playersOnline_ViewHeadingArgs = new PlayersOnline_ViewHeadingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playersOnline_ViewHeadingArgs;
			return true;
		}
	}

	public sealed class PlayersOnline_ViewPosArgs
	{
		public static bool TryParse(object[] wire, out PlayersOnline_ViewPosArgs dto, out string error)
		{
			error = null;
			PlayersOnline_ViewPosArgs playersOnline_ViewPosArgs = new PlayersOnline_ViewPosArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playersOnline_ViewPosArgs;
			return true;
		}
	}

	public sealed class playerSpawnArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerSpawnArgs dto, out string error)
		{
			error = null;
			playerSpawnArgs playerSpawnArgs2 = new playerSpawnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerSpawnArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerSpawnArgs2;
			return true;
		}
	}

	public sealed class PlayerStartedMiningArgs
	{
		public static bool TryParse(object[] wire, out PlayerStartedMiningArgs dto, out string error)
		{
			error = null;
			PlayerStartedMiningArgs playerStartedMiningArgs = new PlayerStartedMiningArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerStartedMiningArgs;
			return true;
		}
	}

	public sealed class playerStartEnterVehicleArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out playerStartEnterVehicleArgs dto, out string error)
		{
			error = null;
			playerStartEnterVehicleArgs playerStartEnterVehicleArgs2 = new playerStartEnterVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerStartEnterVehicleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			playerStartEnterVehicleArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = playerStartEnterVehicleArgs2;
			return true;
		}
	}

	public sealed class playerStartTalkingArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerStartTalkingArgs dto, out string error)
		{
			error = null;
			playerStartTalkingArgs playerStartTalkingArgs2 = new playerStartTalkingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerStartTalkingArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerStartTalkingArgs2;
			return true;
		}
	}

	public sealed class PlayerStopCarryOreArgs
	{
		public static bool TryParse(object[] wire, out PlayerStopCarryOreArgs dto, out string error)
		{
			error = null;
			PlayerStopCarryOreArgs playerStopCarryOreArgs = new PlayerStopCarryOreArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = playerStopCarryOreArgs;
			return true;
		}
	}

	public sealed class playerStopTalkingArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerStopTalkingArgs dto, out string error)
		{
			error = null;
			playerStopTalkingArgs playerStopTalkingArgs2 = new playerStopTalkingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerStopTalkingArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerStopTalkingArgs2;
			return true;
		}
	}

	public sealed class playerStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerStreamInArgs dto, out string error)
		{
			error = null;
			playerStreamInArgs playerStreamInArgs2 = new playerStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerStreamInArgs2;
			return true;
		}
	}

	public sealed class playerStreamOutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out playerStreamOutArgs dto, out string error)
		{
			error = null;
			playerStreamOutArgs playerStreamOutArgs2 = new playerStreamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerStreamOutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = playerStreamOutArgs2;
			return true;
		}
	}

	public sealed class playerWeaponShotArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out playerWeaponShotArgs dto, out string error)
		{
			error = null;
			playerWeaponShotArgs playerWeaponShotArgs2 = new playerWeaponShotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			playerWeaponShotArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			playerWeaponShotArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = playerWeaponShotArgs2;
			return true;
		}
	}

	public sealed class policeArgs
	{
		public static bool TryParse(object[] wire, out policeArgs dto, out string error)
		{
			error = null;
			policeArgs policeArgs2 = new policeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = policeArgs2;
			return true;
		}
	}

	public sealed class policegArgs
	{
		public static bool TryParse(object[] wire, out policegArgs dto, out string error)
		{
			error = null;
			policegArgs policegArgs2 = new policegArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = policegArgs2;
			return true;
		}
	}

	public sealed class popup_list_callbackArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out popup_list_callbackArgs dto, out string error)
		{
			error = null;
			popup_list_callbackArgs popup_list_callbackArgs2 = new popup_list_callbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			popup_list_callbackArgs2.A0 = value;
			dto = popup_list_callbackArgs2;
			return true;
		}
	}

	public sealed class popup_list_selectedArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out popup_list_selectedArgs dto, out string error)
		{
			error = null;
			popup_list_selectedArgs popup_list_selectedArgs2 = new popup_list_selectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			popup_list_selectedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = popup_list_selectedArgs2;
			return true;
		}
	}

	public sealed class pOrgSelectedArgs
	{
		public object A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out pOrgSelectedArgs dto, out string error)
		{
			error = null;
			pOrgSelectedArgs pOrgSelectedArgs2 = new pOrgSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pOrgSelectedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryInt(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			pOrgSelectedArgs2.A1 = value;
			dto = pOrgSelectedArgs2;
			return true;
		}
	}

	public sealed class Port_EndMinigameArgs
	{
		public static bool TryParse(object[] wire, out Port_EndMinigameArgs dto, out string error)
		{
			error = null;
			Port_EndMinigameArgs port_EndMinigameArgs = new Port_EndMinigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = port_EndMinigameArgs;
			return true;
		}
	}

	public sealed class Port_EndMinigameYArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out Port_EndMinigameYArgs dto, out string error)
		{
			error = null;
			Port_EndMinigameYArgs port_EndMinigameYArgs = new Port_EndMinigameYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			port_EndMinigameYArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = port_EndMinigameYArgs;
			return true;
		}
	}

	public sealed class Port_NoEndArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out Port_NoEndArgs dto, out string error)
		{
			error = null;
			Port_NoEndArgs port_NoEndArgs = new Port_NoEndArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			port_NoEndArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = port_NoEndArgs;
			return true;
		}
	}

	public sealed class POSTMAN_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out POSTMAN_RENT_PEDArgs dto, out string error)
		{
			error = null;
			POSTMAN_RENT_PEDArgs pOSTMAN_RENT_PEDArgs = new POSTMAN_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = pOSTMAN_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class pPlayerStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out pPlayerStreamInArgs dto, out string error)
		{
			error = null;
			pPlayerStreamInArgs pPlayerStreamInArgs2 = new pPlayerStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pPlayerStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = pPlayerStreamInArgs2;
			return true;
		}
	}

	public sealed class PressedDangerButtonArgs
	{
		public static bool TryParse(object[] wire, out PressedDangerButtonArgs dto, out string error)
		{
			error = null;
			PressedDangerButtonArgs pressedDangerButtonArgs = new PressedDangerButtonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = pressedDangerButtonArgs;
			return true;
		}
	}

	public sealed class PressedDangerButton_clientArgs
	{
		public static bool TryParse(object[] wire, out PressedDangerButton_clientArgs dto, out string error)
		{
			error = null;
			PressedDangerButton_clientArgs pressedDangerButton_clientArgs = new PressedDangerButton_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = pressedDangerButton_clientArgs;
			return true;
		}
	}

	public sealed class projectileArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public object A4 { get; set; }

		public static bool TryParse(object[] wire, out projectileArgs dto, out string error)
		{
			error = null;
			projectileArgs projectileArgs2 = new projectileArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			projectileArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			projectileArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			projectileArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			projectileArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			projectileArgs2.A4 = ((wire.Length > 4) ? wire[4] : null);
			dto = projectileArgs2;
			return true;
		}
	}

	public sealed class promosyncArgs
	{
		public static bool TryParse(object[] wire, out promosyncArgs dto, out string error)
		{
			error = null;
			promosyncArgs promosyncArgs2 = new promosyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = promosyncArgs2;
			return true;
		}
	}

	public sealed class prop_box_ammo03aArgs
	{
		public static bool TryParse(object[] wire, out prop_box_ammo03aArgs dto, out string error)
		{
			error = null;
			prop_box_ammo03aArgs prop_box_ammo03aArgs2 = new prop_box_ammo03aArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = prop_box_ammo03aArgs2;
			return true;
		}
	}

	public sealed class prop_prlg_snowpileArgs
	{
		public static bool TryParse(object[] wire, out prop_prlg_snowpileArgs dto, out string error)
		{
			error = null;
			prop_prlg_snowpileArgs prop_prlg_snowpileArgs2 = new prop_prlg_snowpileArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = prop_prlg_snowpileArgs2;
			return true;
		}
	}

	public sealed class pSelectedArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out pSelectedArgs dto, out string error)
		{
			error = null;
			pSelectedArgs pSelectedArgs2 = new pSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			pSelectedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			pSelectedArgs2.A1 = value;
			dto = pSelectedArgs2;
			return true;
		}
	}

	public sealed class ptimeArgs
	{
		public static bool TryParse(object[] wire, out ptimeArgs dto, out string error)
		{
			error = null;
			ptimeArgs ptimeArgs2 = new ptimeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ptimeArgs2;
			return true;
		}
	}

	public sealed class radio_modeArgs
	{
		public static bool TryParse(object[] wire, out radio_modeArgs dto, out string error)
		{
			error = null;
			radio_modeArgs radio_modeArgs2 = new radio_modeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = radio_modeArgs2;
			return true;
		}
	}

	public sealed class redArgs
	{
		public static bool TryParse(object[] wire, out redArgs dto, out string error)
		{
			error = null;
			redArgs redArgs2 = new redArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = redArgs2;
			return true;
		}
	}

	public sealed class redeemedArgs
	{
		public static bool TryParse(object[] wire, out redeemedArgs dto, out string error)
		{
			error = null;
			redeemedArgs redeemedArgs2 = new redeemedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = redeemedArgs2;
			return true;
		}
	}

	public sealed class rednameArgs
	{
		public static bool TryParse(object[] wire, out rednameArgs dto, out string error)
		{
			error = null;
			rednameArgs rednameArgs2 = new rednameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = rednameArgs2;
			return true;
		}
	}

	public sealed class redzoneArgs
	{
		public static bool TryParse(object[] wire, out redzoneArgs dto, out string error)
		{
			error = null;
			redzoneArgs redzoneArgs2 = new redzoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = redzoneArgs2;
			return true;
		}
	}

	public sealed class refreshArgs
	{
		public static bool TryParse(object[] wire, out refreshArgs dto, out string error)
		{
			error = null;
			refreshArgs refreshArgs2 = new refreshArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = refreshArgs2;
			return true;
		}
	}

	public sealed class refreshmonthlyloginArgs
	{
		public static bool TryParse(object[] wire, out refreshmonthlyloginArgs dto, out string error)
		{
			error = null;
			refreshmonthlyloginArgs refreshmonthlyloginArgs2 = new refreshmonthlyloginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = refreshmonthlyloginArgs2;
			return true;
		}
	}

	public sealed class refreshshopsupplyArgs
	{
		public static bool TryParse(object[] wire, out refreshshopsupplyArgs dto, out string error)
		{
			error = null;
			refreshshopsupplyArgs refreshshopsupplyArgs2 = new refreshshopsupplyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = refreshshopsupplyArgs2;
			return true;
		}
	}

	public sealed class refreshsystemstateArgs
	{
		public static bool TryParse(object[] wire, out refreshsystemstateArgs dto, out string error)
		{
			error = null;
			refreshsystemstateArgs refreshsystemstateArgs2 = new refreshsystemstateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = refreshsystemstateArgs2;
			return true;
		}
	}

	public sealed class registration_cancelArgs
	{
		public static bool TryParse(object[] wire, out registration_cancelArgs dto, out string error)
		{
			error = null;
			registration_cancelArgs registration_cancelArgs2 = new registration_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = registration_cancelArgs2;
			return true;
		}
	}

	public sealed class reissue_sentArgs
	{
		public static bool TryParse(object[] wire, out reissue_sentArgs dto, out string error)
		{
			error = null;
			reissue_sentArgs reissue_sentArgs2 = new reissue_sentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = reissue_sentArgs2;
			return true;
		}
	}

	public sealed class releasereportArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out releasereportArgs dto, out string error)
		{
			error = null;
			releasereportArgs releasereportArgs2 = new releasereportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			releasereportArgs2.A0 = value;
			dto = releasereportArgs2;
			return true;
		}
	}

	public sealed class reloadresourcesArgs
	{
		public static bool TryParse(object[] wire, out reloadresourcesArgs dto, out string error)
		{
			error = null;
			reloadresourcesArgs reloadresourcesArgs2 = new reloadresourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = reloadresourcesArgs2;
			return true;
		}
	}

	public sealed class remove_voice_listenerArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out remove_voice_listenerArgs dto, out string error)
		{
			error = null;
			remove_voice_listenerArgs remove_voice_listenerArgs2 = new remove_voice_listenerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			remove_voice_listenerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = remove_voice_listenerArgs2;
			return true;
		}
	}

	public sealed class remove_voice_listenersArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out remove_voice_listenersArgs dto, out string error)
		{
			error = null;
			remove_voice_listenersArgs remove_voice_listenersArgs2 = new remove_voice_listenersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			remove_voice_listenersArgs2.A0 = value;
			dto = remove_voice_listenersArgs2;
			return true;
		}
	}

	public sealed class removegarageArgs
	{
		public static bool TryParse(object[] wire, out removegarageArgs dto, out string error)
		{
			error = null;
			removegarageArgs removegarageArgs2 = new removegarageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = removegarageArgs2;
			return true;
		}
	}

	public sealed class removehouseArgs
	{
		public static bool TryParse(object[] wire, out removehouseArgs dto, out string error)
		{
			error = null;
			removehouseArgs removehouseArgs2 = new removehouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = removehouseArgs2;
			return true;
		}
	}

	public sealed class removelotfromauctionArgs
	{
		public static bool TryParse(object[] wire, out removelotfromauctionArgs dto, out string error)
		{
			error = null;
			removelotfromauctionArgs removelotfromauctionArgs2 = new removelotfromauctionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = removelotfromauctionArgs2;
			return true;
		}
	}

	public sealed class removesafeArgs
	{
		public static bool TryParse(object[] wire, out removesafeArgs dto, out string error)
		{
			error = null;
			removesafeArgs removesafeArgs2 = new removesafeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = removesafeArgs2;
			return true;
		}
	}

	public sealed class removewhitelistipArgs
	{
		public static bool TryParse(object[] wire, out removewhitelistipArgs dto, out string error)
		{
			error = null;
			removewhitelistipArgs removewhitelistipArgs2 = new removewhitelistipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = removewhitelistipArgs2;
			return true;
		}
	}

	public sealed class renderArgs
	{
		public static bool TryParse(object[] wire, out renderArgs dto, out string error)
		{
			error = null;
			renderArgs renderArgs2 = new renderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = renderArgs2;
			return true;
		}
	}

	public sealed class report_hud_stats_jsonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out report_hud_stats_jsonArgs dto, out string error)
		{
			error = null;
			report_hud_stats_jsonArgs report_hud_stats_jsonArgs2 = new report_hud_stats_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			report_hud_stats_jsonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = report_hud_stats_jsonArgs2;
			return true;
		}
	}

	public sealed class report_settings_jsonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out report_settings_jsonArgs dto, out string error)
		{
			error = null;
			report_settings_jsonArgs report_settings_jsonArgs2 = new report_settings_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			report_settings_jsonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = report_settings_jsonArgs2;
			return true;
		}
	}

	public sealed class requestAdminReportTicketArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out requestAdminReportTicketArgs dto, out string error)
		{
			error = null;
			requestAdminReportTicketArgs requestAdminReportTicketArgs2 = new requestAdminReportTicketArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			requestAdminReportTicketArgs2.A0 = value;
			dto = requestAdminReportTicketArgs2;
			return true;
		}
	}

	public sealed class requestPlayerReportArgs
	{
		public static bool TryParse(object[] wire, out requestPlayerReportArgs dto, out string error)
		{
			error = null;
			requestPlayerReportArgs requestPlayerReportArgs2 = new requestPlayerReportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = requestPlayerReportArgs2;
			return true;
		}
	}

	public sealed class requestPlayerReportTicketArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out requestPlayerReportTicketArgs dto, out string error)
		{
			error = null;
			requestPlayerReportTicketArgs requestPlayerReportTicketArgs2 = new requestPlayerReportTicketArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			requestPlayerReportTicketArgs2.A0 = value;
			dto = requestPlayerReportTicketArgs2;
			return true;
		}
	}

	public sealed class resethaircdArgs
	{
		public static bool TryParse(object[] wire, out resethaircdArgs dto, out string error)
		{
			error = null;
			resethaircdArgs resethaircdArgs2 = new resethaircdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resethaircdArgs2;
			return true;
		}
	}

	public sealed class resetmyviewArgs
	{
		public static bool TryParse(object[] wire, out resetmyviewArgs dto, out string error)
		{
			error = null;
			resetmyviewArgs resetmyviewArgs2 = new resetmyviewArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resetmyviewArgs2;
			return true;
		}
	}

	public sealed class resetquestcooldownArgs
	{
		public static bool TryParse(object[] wire, out resetquestcooldownArgs dto, out string error)
		{
			error = null;
			resetquestcooldownArgs resetquestcooldownArgs2 = new resetquestcooldownArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resetquestcooldownArgs2;
			return true;
		}
	}

	public sealed class resourceSell_closeMenuArgs
	{
		public static bool TryParse(object[] wire, out resourceSell_closeMenuArgs dto, out string error)
		{
			error = null;
			resourceSell_closeMenuArgs resourceSell_closeMenuArgs2 = new resourceSell_closeMenuArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resourceSell_closeMenuArgs2;
			return true;
		}
	}

	public sealed class resourceSell_playerSellArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out resourceSell_playerSellArgs dto, out string error)
		{
			error = null;
			resourceSell_playerSellArgs resourceSell_playerSellArgs2 = new resourceSell_playerSellArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			resourceSell_playerSellArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			resourceSell_playerSellArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			resourceSell_playerSellArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = resourceSell_playerSellArgs2;
			return true;
		}
	}

	public sealed class resourceStone_cancelLocalArgs
	{
		public static bool TryParse(object[] wire, out resourceStone_cancelLocalArgs dto, out string error)
		{
			error = null;
			resourceStone_cancelLocalArgs resourceStone_cancelLocalArgs2 = new resourceStone_cancelLocalArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resourceStone_cancelLocalArgs2;
			return true;
		}
	}

	public sealed class resourceStone_stopLocalArgs
	{
		public static bool TryParse(object[] wire, out resourceStone_stopLocalArgs dto, out string error)
		{
			error = null;
			resourceStone_stopLocalArgs resourceStone_stopLocalArgs2 = new resourceStone_stopLocalArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resourceStone_stopLocalArgs2;
			return true;
		}
	}

	public sealed class resourceStone_cancelArgs
	{
		public static bool TryParse(object[] wire, out resourceStone_cancelArgs dto, out string error)
		{
			error = null;
			resourceStone_cancelArgs resourceStone_cancelArgs2 = new resourceStone_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resourceStone_cancelArgs2;
			return true;
		}
	}

	public sealed class resourceStone_finishArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out resourceStone_finishArgs dto, out string error)
		{
			error = null;
			resourceStone_finishArgs resourceStone_finishArgs2 = new resourceStone_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			resourceStone_finishArgs2.A0 = value;
			dto = resourceStone_finishArgs2;
			return true;
		}
	}

	public sealed class resourceStone_hitArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out resourceStone_hitArgs dto, out string error)
		{
			error = null;
			resourceStone_hitArgs resourceStone_hitArgs2 = new resourceStone_hitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			resourceStone_hitArgs2.A0 = value;
			dto = resourceStone_hitArgs2;
			return true;
		}
	}

	public sealed class resourceStone_requestSyncArgs
	{
		public static bool TryParse(object[] wire, out resourceStone_requestSyncArgs dto, out string error)
		{
			error = null;
			resourceStone_requestSyncArgs resourceStone_requestSyncArgs2 = new resourceStone_requestSyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resourceStone_requestSyncArgs2;
			return true;
		}
	}

	public sealed class resourceStone_startArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out resourceStone_startArgs dto, out string error)
		{
			error = null;
			resourceStone_startArgs resourceStone_startArgs2 = new resourceStone_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			resourceStone_startArgs2.A0 = value;
			dto = resourceStone_startArgs2;
			return true;
		}
	}

	public sealed class respawnallvehiclesArgs
	{
		public static bool TryParse(object[] wire, out respawnallvehiclesArgs dto, out string error)
		{
			error = null;
			respawnallvehiclesArgs respawnallvehiclesArgs2 = new respawnallvehiclesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = respawnallvehiclesArgs2;
			return true;
		}
	}

	public sealed class resstockArgs
	{
		public static bool TryParse(object[] wire, out resstockArgs dto, out string error)
		{
			error = null;
			resstockArgs resstockArgs2 = new resstockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resstockArgs2;
			return true;
		}
	}

	public sealed class restart_addArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out restart_addArgs dto, out string error)
		{
			error = null;
			restart_addArgs restart_addArgs2 = new restart_addArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			restart_addArgs2.A0 = value;
			dto = restart_addArgs2;
			return true;
		}
	}

	public sealed class restart_sendArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out restart_sendArgs dto, out string error)
		{
			error = null;
			restart_sendArgs restart_sendArgs2 = new restart_sendArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			restart_sendArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			restart_sendArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = restart_sendArgs2;
			return true;
		}
	}

	public sealed class restorepassArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out restorepassArgs dto, out string error)
		{
			error = null;
			restorepassArgs restorepassArgs2 = new restorepassArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			restorepassArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			restorepassArgs2.A1 = value2;
			dto = restorepassArgs2;
			return true;
		}
	}

	public sealed class resumeTimeArgs
	{
		public static bool TryParse(object[] wire, out resumeTimeArgs dto, out string error)
		{
			error = null;
			resumeTimeArgs resumeTimeArgs2 = new resumeTimeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = resumeTimeArgs2;
			return true;
		}
	}

	public sealed class reviveArgs
	{
		public static bool TryParse(object[] wire, out reviveArgs dto, out string error)
		{
			error = null;
			reviveArgs reviveArgs2 = new reviveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = reviveArgs2;
			return true;
		}
	}

	public sealed class ReviveFuncEventArgs
	{
		public static bool TryParse(object[] wire, out ReviveFuncEventArgs dto, out string error)
		{
			error = null;
			ReviveFuncEventArgs e = new ReviveFuncEventArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e;
			return true;
		}
	}

	public sealed class RG_MINE_ANIM_GENArgs
	{
		public static bool TryParse(object[] wire, out RG_MINE_ANIM_GENArgs dto, out string error)
		{
			error = null;
			RG_MINE_ANIM_GENArgs rG_MINE_ANIM_GENArgs = new RG_MINE_ANIM_GENArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = rG_MINE_ANIM_GENArgs;
			return true;
		}
	}

	public sealed class RG_MINE_CLICKSArgs
	{
		public static bool TryParse(object[] wire, out RG_MINE_CLICKSArgs dto, out string error)
		{
			error = null;
			RG_MINE_CLICKSArgs rG_MINE_CLICKSArgs = new RG_MINE_CLICKSArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = rG_MINE_CLICKSArgs;
			return true;
		}
	}

	public sealed class RG_MINE_POINTArgs
	{
		public static bool TryParse(object[] wire, out RG_MINE_POINTArgs dto, out string error)
		{
			error = null;
			RG_MINE_POINTArgs rG_MINE_POINTArgs = new RG_MINE_POINTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = rG_MINE_POINTArgs;
			return true;
		}
	}

	public sealed class ROULETTEArgs
	{
		public static bool TryParse(object[] wire, out ROULETTEArgs dto, out string error)
		{
			error = null;
			ROULETTEArgs rOULETTEArgs = new ROULETTEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = rOULETTEArgs;
			return true;
		}
	}

	public sealed class sacArgs
	{
		public static bool TryParse(object[] wire, out sacArgs dto, out string error)
		{
			error = null;
			sacArgs sacArgs2 = new sacArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sacArgs2;
			return true;
		}
	}

	public sealed class saveArgs
	{
		public static bool TryParse(object[] wire, out saveArgs dto, out string error)
		{
			error = null;
			saveArgs saveArgs2 = new saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = saveArgs2;
			return true;
		}
	}

	public sealed class savecamArgs
	{
		public static bool TryParse(object[] wire, out savecamArgs dto, out string error)
		{
			error = null;
			savecamArgs savecamArgs2 = new savecamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = savecamArgs2;
			return true;
		}
	}

	public sealed class saveCamCoordsArgs
	{
		public string A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public float A5 { get; set; }

		public float A6 { get; set; }

		public float A7 { get; set; }

		public static bool TryParse(object[] wire, out saveCamCoordsArgs dto, out string error)
		{
			error = null;
			saveCamCoordsArgs saveCamCoordsArgs2 = new saveCamCoordsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 8)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A5 = value6;
			if (!TryFloat(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A6 = value7;
			if (!TryFloat(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			saveCamCoordsArgs2.A7 = value8;
			dto = saveCamCoordsArgs2;
			return true;
		}
	}

	public sealed class saveEspStateArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out saveEspStateArgs dto, out string error)
		{
			error = null;
			saveEspStateArgs saveEspStateArgs2 = new saveEspStateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			saveEspStateArgs2.A0 = value;
			dto = saveEspStateArgs2;
			return true;
		}
	}

	public sealed class saveserverArgs
	{
		public static bool TryParse(object[] wire, out saveserverArgs dto, out string error)
		{
			error = null;
			saveserverArgs saveserverArgs2 = new saveserverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = saveserverArgs2;
			return true;
		}
	}

	public sealed class SAW_HAS_BLANKArgs
	{
		public static bool TryParse(object[] wire, out SAW_HAS_BLANKArgs dto, out string error)
		{
			error = null;
			SAW_HAS_BLANKArgs sAW_HAS_BLANKArgs = new SAW_HAS_BLANKArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_HAS_BLANKArgs;
			return true;
		}
	}

	public sealed class SAW_IN_FACTORYArgs
	{
		public static bool TryParse(object[] wire, out SAW_IN_FACTORYArgs dto, out string error)
		{
			error = null;
			SAW_IN_FACTORYArgs sAW_IN_FACTORYArgs = new SAW_IN_FACTORYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_IN_FACTORYArgs;
			return true;
		}
	}

	public sealed class SAW_MINIGAMEArgs
	{
		public static bool TryParse(object[] wire, out SAW_MINIGAMEArgs dto, out string error)
		{
			error = null;
			SAW_MINIGAMEArgs sAW_MINIGAMEArgs = new SAW_MINIGAMEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_MINIGAMEArgs;
			return true;
		}
	}

	public sealed class SAW_MINIGAME_ATArgs
	{
		public static bool TryParse(object[] wire, out SAW_MINIGAME_ATArgs dto, out string error)
		{
			error = null;
			SAW_MINIGAME_ATArgs sAW_MINIGAME_ATArgs = new SAW_MINIGAME_ATArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_MINIGAME_ATArgs;
			return true;
		}
	}

	public sealed class SAW_MINIGAME_CDArgs
	{
		public static bool TryParse(object[] wire, out SAW_MINIGAME_CDArgs dto, out string error)
		{
			error = null;
			SAW_MINIGAME_CDArgs sAW_MINIGAME_CDArgs = new SAW_MINIGAME_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_MINIGAME_CDArgs;
			return true;
		}
	}

	public sealed class SAW_ON_WORKArgs
	{
		public static bool TryParse(object[] wire, out SAW_ON_WORKArgs dto, out string error)
		{
			error = null;
			SAW_ON_WORKArgs sAW_ON_WORKArgs = new SAW_ON_WORKArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_ON_WORKArgs;
			return true;
		}
	}

	public sealed class SAW_RESERVEDArgs
	{
		public static bool TryParse(object[] wire, out SAW_RESERVEDArgs dto, out string error)
		{
			error = null;
			SAW_RESERVEDArgs sAW_RESERVEDArgs = new SAW_RESERVEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_RESERVEDArgs;
			return true;
		}
	}

	public sealed class SAW_TP_CDArgs
	{
		public static bool TryParse(object[] wire, out SAW_TP_CDArgs dto, out string error)
		{
			error = null;
			SAW_TP_CDArgs sAW_TP_CDArgs = new SAW_TP_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_TP_CDArgs;
			return true;
		}
	}

	public sealed class SAW_ZONE_EJECT_CDArgs
	{
		public static bool TryParse(object[] wire, out SAW_ZONE_EJECT_CDArgs dto, out string error)
		{
			error = null;
			SAW_ZONE_EJECT_CDArgs sAW_ZONE_EJECT_CDArgs = new SAW_ZONE_EJECT_CDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sAW_ZONE_EJECT_CDArgs;
			return true;
		}
	}

	public sealed class sawmill_cancelArgs
	{
		public static bool TryParse(object[] wire, out sawmill_cancelArgs dto, out string error)
		{
			error = null;
			sawmill_cancelArgs sawmill_cancelArgs2 = new sawmill_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sawmill_cancelArgs2;
			return true;
		}
	}

	public sealed class sawmill_finishArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out sawmill_finishArgs dto, out string error)
		{
			error = null;
			sawmill_finishArgs sawmill_finishArgs2 = new sawmill_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sawmill_finishArgs2.A0 = value;
			dto = sawmill_finishArgs2;
			return true;
		}
	}

	public sealed class sbanArgs
	{
		public static bool TryParse(object[] wire, out sbanArgs dto, out string error)
		{
			error = null;
			sbanArgs sbanArgs2 = new sbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sbanArgs2;
			return true;
		}
	}

	public sealed class scannerArgs
	{
		public static bool TryParse(object[] wire, out scannerArgs dto, out string error)
		{
			error = null;
			scannerArgs scannerArgs2 = new scannerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = scannerArgs2;
			return true;
		}
	}

	public sealed class screenFadeInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out screenFadeInArgs dto, out string error)
		{
			error = null;
			screenFadeInArgs screenFadeInArgs2 = new screenFadeInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			screenFadeInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = screenFadeInArgs2;
			return true;
		}
	}

	public sealed class SELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs
	{
		public static bool TryParse(object[] wire, out SELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs dto, out string error)
		{
			error = null;
			SELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs sELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs = new SELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sELECT_id_uuid_messanges_admin_uuid_opened_closed_FROM_reports_WHERE_closed_IS_NULL_ORDER_BY_opened_ASC_id_ASCArgs;
			return true;
		}
	}

	public sealed class selectcharArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out selectcharArgs dto, out string error)
		{
			error = null;
			selectcharArgs selectcharArgs2 = new selectcharArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			selectcharArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			selectcharArgs2.A1 = value2;
			dto = selectcharArgs2;
			return true;
		}
	}

	public sealed class selectEventClientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out selectEventClientArgs dto, out string error)
		{
			error = null;
			selectEventClientArgs selectEventClientArgs2 = new selectEventClientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			selectEventClientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = selectEventClientArgs2;
			return true;
		}
	}

	public sealed class selectEventServerArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out selectEventServerArgs dto, out string error)
		{
			error = null;
			selectEventServerArgs selectEventServerArgs2 = new selectEventServerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			selectEventServerArgs2.A0 = value;
			dto = selectEventServerArgs2;
			return true;
		}
	}

	public sealed class sendcreatorArgs
	{
		public static bool TryParse(object[] wire, out sendcreatorArgs dto, out string error)
		{
			error = null;
			sendcreatorArgs sendcreatorArgs2 = new sendcreatorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sendcreatorArgs2;
			return true;
		}
	}

	public sealed class sendcreator_directArgs
	{
		public static bool TryParse(object[] wire, out sendcreator_directArgs dto, out string error)
		{
			error = null;
			sendcreator_directArgs sendcreator_directArgs2 = new sendcreator_directArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sendcreator_directArgs2;
			return true;
		}
	}

	public sealed class sendreportArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out sendreportArgs dto, out string error)
		{
			error = null;
			sendreportArgs sendreportArgs2 = new sendreportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sendreportArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			sendreportArgs2.A1 = value2;
			dto = sendreportArgs2;
			return true;
		}
	}

	public sealed class sendreport_imageArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out sendreport_imageArgs dto, out string error)
		{
			error = null;
			sendreport_imageArgs sendreport_imageArgs2 = new sendreport_imageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sendreport_imageArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			sendreport_imageArgs2.A1 = value2;
			dto = sendreport_imageArgs2;
			return true;
		}
	}

	public sealed class sendReportFromClientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out sendReportFromClientArgs dto, out string error)
		{
			error = null;
			sendReportFromClientArgs sendReportFromClientArgs2 = new sendReportFromClientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sendReportFromClientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = sendReportFromClientArgs2;
			return true;
		}
	}

	public sealed class sendReportFromClientImageArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out sendReportFromClientImageArgs dto, out string error)
		{
			error = null;
			sendReportFromClientImageArgs sendReportFromClientImageArgs2 = new sendReportFromClientImageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sendReportFromClientImageArgs2.A0 = value;
			dto = sendReportFromClientImageArgs2;
			return true;
		}
	}

	public sealed class sendreportimageArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out sendreportimageArgs dto, out string error)
		{
			error = null;
			sendreportimageArgs sendreportimageArgs2 = new sendreportimageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sendreportimageArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			sendreportimageArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = sendreportimageArgs2;
			return true;
		}
	}

	public sealed class Server_ChangeHealthStateArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Server_ChangeHealthStateArgs dto, out string error)
		{
			error = null;
			Server_ChangeHealthStateArgs server_ChangeHealthStateArgs = new Server_ChangeHealthStateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_ChangeHealthStateArgs.A0 = value;
			dto = server_ChangeHealthStateArgs;
			return true;
		}
	}

	public sealed class server_donate_buyRubArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buyRubArgs dto, out string error)
		{
			error = null;
			server_donate_buyRubArgs server_donate_buyRubArgs2 = new server_donate_buyRubArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buyRubArgs2.A0 = value;
			dto = server_donate_buyRubArgs2;
			return true;
		}
	}

	public sealed class server_donate_buySpecialCarArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buySpecialCarArgs dto, out string error)
		{
			error = null;
			server_donate_buySpecialCarArgs server_donate_buySpecialCarArgs2 = new server_donate_buySpecialCarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buySpecialCarArgs2.A0 = value;
			dto = server_donate_buySpecialCarArgs2;
			return true;
		}
	}

	public sealed class server_playermenu_openArgs
	{
		public static bool TryParse(object[] wire, out server_playermenu_openArgs dto, out string error)
		{
			error = null;
			server_playermenu_openArgs server_playermenu_openArgs2 = new server_playermenu_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_playermenu_openArgs2;
			return true;
		}
	}

	public sealed class server_OnHospitalDialogCallbackArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_OnHospitalDialogCallbackArgs dto, out string error)
		{
			error = null;
			server_OnHospitalDialogCallbackArgs server_OnHospitalDialogCallbackArgs2 = new server_OnHospitalDialogCallbackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_OnHospitalDialogCallbackArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_OnHospitalDialogCallbackArgs2.A1 = value2;
			dto = server_OnHospitalDialogCallbackArgs2;
			return true;
		}
	}

	public sealed class server_accounts_load_characterArgs
	{
		public static bool TryParse(object[] wire, out server_accounts_load_characterArgs dto, out string error)
		{
			error = null;
			server_accounts_load_characterArgs server_accounts_load_characterArgs2 = new server_accounts_load_characterArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_accounts_load_characterArgs2;
			return true;
		}
	}

	public sealed class server_activityWar_openArgs
	{
		public static bool TryParse(object[] wire, out server_activityWar_openArgs dto, out string error)
		{
			error = null;
			server_activityWar_openArgs server_activityWar_openArgs2 = new server_activityWar_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_activityWar_openArgs2;
			return true;
		}
	}

	public sealed class server_activityWar_shootEventArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_activityWar_shootEventArgs dto, out string error)
		{
			error = null;
			server_activityWar_shootEventArgs e = new server_activityWar_shootEventArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			e.A0 = value;
			dto = e;
			return true;
		}
	}

	public sealed class server_admin_acRuleSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_admin_acRuleSaveArgs dto, out string error)
		{
			error = null;
			server_admin_acRuleSaveArgs server_admin_acRuleSaveArgs2 = new server_admin_acRuleSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_admin_acRuleSaveArgs2.A0 = value;
			dto = server_admin_acRuleSaveArgs2;
			return true;
		}
	}

	public sealed class server_advert_deleteArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_deleteArgs dto, out string error)
		{
			error = null;
			server_advert_deleteArgs server_advert_deleteArgs2 = new server_advert_deleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_deleteArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_advert_deleteArgs2.A1 = value2;
			dto = server_advert_deleteArgs2;
			return true;
		}
	}

	public sealed class server_advert_getlogsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_getlogsArgs dto, out string error)
		{
			error = null;
			server_advert_getlogsArgs server_advert_getlogsArgs2 = new server_advert_getlogsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_getlogsArgs2.A0 = value;
			dto = server_advert_getlogsArgs2;
			return true;
		}
	}

	public sealed class server_advert_getStatsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_getStatsArgs dto, out string error)
		{
			error = null;
			server_advert_getStatsArgs server_advert_getStatsArgs2 = new server_advert_getStatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_getStatsArgs2.A0 = value;
			dto = server_advert_getStatsArgs2;
			return true;
		}
	}

	public sealed class server_advert_openArgs
	{
		public static bool TryParse(object[] wire, out server_advert_openArgs dto, out string error)
		{
			error = null;
			server_advert_openArgs server_advert_openArgs2 = new server_advert_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_advert_openArgs2;
			return true;
		}
	}

	public sealed class server_advert_phoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_phoneArgs dto, out string error)
		{
			error = null;
			server_advert_phoneArgs server_advert_phoneArgs2 = new server_advert_phoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_phoneArgs2.A0 = value;
			dto = server_advert_phoneArgs2;
			return true;
		}
	}

	public sealed class server_advert_sendArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_sendArgs dto, out string error)
		{
			error = null;
			server_advert_sendArgs server_advert_sendArgs2 = new server_advert_sendArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_sendArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_advert_sendArgs2.A1 = value2;
			dto = server_advert_sendArgs2;
			return true;
		}
	}

	public sealed class server_advert_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_advert_takeArgs dto, out string error)
		{
			error = null;
			server_advert_takeArgs server_advert_takeArgs2 = new server_advert_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_advert_takeArgs2.A0 = value;
			dto = server_advert_takeArgs2;
			return true;
		}
	}

	public sealed class server_animation_bindArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_animation_bindArgs dto, out string error)
		{
			error = null;
			server_animation_bindArgs server_animation_bindArgs2 = new server_animation_bindArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_animation_bindArgs2.A0 = value;
			dto = server_animation_bindArgs2;
			return true;
		}
	}

	public sealed class server_animation_playArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_animation_playArgs dto, out string error)
		{
			error = null;
			server_animation_playArgs server_animation_playArgs2 = new server_animation_playArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_animation_playArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_animation_playArgs2.A1 = value2;
			dto = server_animation_playArgs2;
			return true;
		}
	}

	public sealed class server_animation_timedUseReadyArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_animation_timedUseReadyArgs dto, out string error)
		{
			error = null;
			server_animation_timedUseReadyArgs server_animation_timedUseReadyArgs2 = new server_animation_timedUseReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_animation_timedUseReadyArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_animation_timedUseReadyArgs2.A1 = value2;
			dto = server_animation_timedUseReadyArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_clientBehaviourArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_clientBehaviourArgs dto, out string error)
		{
			error = null;
			server_anticheat_clientBehaviourArgs server_anticheat_clientBehaviourArgs2 = new server_anticheat_clientBehaviourArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_anticheat_clientBehaviourArgs2.A0 = value;
			server_anticheat_clientBehaviourArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			dto = server_anticheat_clientBehaviourArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_clientCefScriptInterventionArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_clientCefScriptInterventionArgs dto, out string error)
		{
			error = null;
			server_anticheat_clientCefScriptInterventionArgs server_anticheat_clientCefScriptInterventionArgs2 = new server_anticheat_clientCefScriptInterventionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_anticheat_clientCefScriptInterventionArgs2.A0 = value;
			dto = server_anticheat_clientCefScriptInterventionArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_doubledamageArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_doubledamageArgs dto, out string error)
		{
			error = null;
			server_anticheat_doubledamageArgs server_anticheat_doubledamageArgs2 = new server_anticheat_doubledamageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_anticheat_doubledamageArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_anticheat_doubledamageArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_hitboxArgs
	{
		public static bool TryParse(object[] wire, out server_anticheat_hitboxArgs dto, out string error)
		{
			error = null;
			server_anticheat_hitboxArgs server_anticheat_hitboxArgs2 = new server_anticheat_hitboxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_anticheat_hitboxArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_sameboneArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_sameboneArgs dto, out string error)
		{
			error = null;
			server_anticheat_sameboneArgs server_anticheat_sameboneArgs2 = new server_anticheat_sameboneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_anticheat_sameboneArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_anticheat_sameboneArgs2.A1 = value2;
			dto = server_anticheat_sameboneArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_tacArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_tacArgs dto, out string error)
		{
			error = null;
			server_anticheat_tacArgs server_anticheat_tacArgs2 = new server_anticheat_tacArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_anticheat_tacArgs2.A0 = value;
			server_anticheat_tacArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			dto = server_anticheat_tacArgs2;
			return true;
		}
	}

	public sealed class server_anticheat_vehicleSlapperArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_anticheat_vehicleSlapperArgs dto, out string error)
		{
			error = null;
			server_anticheat_vehicleSlapperArgs server_anticheat_vehicleSlapperArgs2 = new server_anticheat_vehicleSlapperArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_anticheat_vehicleSlapperArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_anticheat_vehicleSlapperArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_anticheat_vehicleSlapperArgs2.A2 = value3;
			dto = server_anticheat_vehicleSlapperArgs2;
			return true;
		}
	}

	public sealed class server_appearance_readyHandledArgs
	{
		public static bool TryParse(object[] wire, out server_appearance_readyHandledArgs dto, out string error)
		{
			error = null;
			server_appearance_readyHandledArgs server_appearance_readyHandledArgs2 = new server_appearance_readyHandledArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_appearance_readyHandledArgs2;
			return true;
		}
	}

	public sealed class server_armorskins_catalogArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_armorskins_catalogArgs dto, out string error)
		{
			error = null;
			server_armorskins_catalogArgs server_armorskins_catalogArgs2 = new server_armorskins_catalogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_armorskins_catalogArgs2.A0 = value;
			dto = server_armorskins_catalogArgs2;
			return true;
		}
	}

	public sealed class server_armorskins_equipArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_armorskins_equipArgs dto, out string error)
		{
			error = null;
			server_armorskins_equipArgs server_armorskins_equipArgs2 = new server_armorskins_equipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_armorskins_equipArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_armorskins_equipArgs2.A1 = value2;
			dto = server_armorskins_equipArgs2;
			return true;
		}
	}

	public sealed class server_atm_actionArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_atm_actionArgs dto, out string error)
		{
			error = null;
			server_atm_actionArgs server_atm_actionArgs2 = new server_atm_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_atm_actionArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_atm_actionArgs2.A1 = value2;
			server_atm_actionArgs2.A2 = ((wire.Length > 2 && wire[2] != null) ? wire[2].ToString() : null);
			dto = server_atm_actionArgs2;
			return true;
		}
	}

	public sealed class server_atm_buyArgs
	{
		public static bool TryParse(object[] wire, out server_atm_buyArgs dto, out string error)
		{
			error = null;
			server_atm_buyArgs server_atm_buyArgs2 = new server_atm_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_atm_buyArgs2;
			return true;
		}
	}

	public sealed class server_atm_change_pageArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_atm_change_pageArgs dto, out string error)
		{
			error = null;
			server_atm_change_pageArgs server_atm_change_pageArgs2 = new server_atm_change_pageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_atm_change_pageArgs2.A0 = value;
			dto = server_atm_change_pageArgs2;
			return true;
		}
	}

	public sealed class server_atm_closeArgs
	{
		public static bool TryParse(object[] wire, out server_atm_closeArgs dto, out string error)
		{
			error = null;
			server_atm_closeArgs server_atm_closeArgs2 = new server_atm_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_atm_closeArgs2;
			return true;
		}
	}

	public sealed class server_atm_manage_buyChecksArgs
	{
		public static bool TryParse(object[] wire, out server_atm_manage_buyChecksArgs dto, out string error)
		{
			error = null;
			server_atm_manage_buyChecksArgs server_atm_manage_buyChecksArgs2 = new server_atm_manage_buyChecksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_atm_manage_buyChecksArgs2;
			return true;
		}
	}

	public sealed class server_atm_manage_setMarkupArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_atm_manage_setMarkupArgs dto, out string error)
		{
			error = null;
			server_atm_manage_setMarkupArgs server_atm_manage_setMarkupArgs2 = new server_atm_manage_setMarkupArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_atm_manage_setMarkupArgs2.A0 = value;
			dto = server_atm_manage_setMarkupArgs2;
			return true;
		}
	}

	public sealed class server_atm_select_propertyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_atm_select_propertyArgs dto, out string error)
		{
			error = null;
			server_atm_select_propertyArgs server_atm_select_propertyArgs2 = new server_atm_select_propertyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_atm_select_propertyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_atm_select_propertyArgs2.A1 = value2;
			dto = server_atm_select_propertyArgs2;
			return true;
		}
	}

	public sealed class server_barber_buyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public float A4 { get; set; }

		public bool A5 { get; set; }

		public string A6 { get; set; }

		public static bool TryParse(object[] wire, out server_barber_buyArgs dto, out string error)
		{
			error = null;
			server_barber_buyArgs server_barber_buyArgs2 = new server_barber_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A4 = value5;
			if (!TryBool(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_barber_buyArgs2.A5 = value6;
			server_barber_buyArgs2.A6 = ((wire.Length > 6 && wire[6] != null) ? wire[6].ToString() : null);
			dto = server_barber_buyArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_buyExpPackArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_buyExpPackArgs dto, out string error)
		{
			error = null;
			server_battlepass_buyExpPackArgs server_battlepass_buyExpPackArgs2 = new server_battlepass_buyExpPackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_buyExpPackArgs2.A0 = value;
			dto = server_battlepass_buyExpPackArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_buyKingStartArgs
	{
		public static bool TryParse(object[] wire, out server_battlepass_buyKingStartArgs dto, out string error)
		{
			error = null;
			server_battlepass_buyKingStartArgs server_battlepass_buyKingStartArgs2 = new server_battlepass_buyKingStartArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_battlepass_buyKingStartArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_buyPremiumArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_buyPremiumArgs dto, out string error)
		{
			error = null;
			server_battlepass_buyPremiumArgs server_battlepass_buyPremiumArgs2 = new server_battlepass_buyPremiumArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_buyPremiumArgs2.A0 = value;
			dto = server_battlepass_buyPremiumArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_buyPremiumTierArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_buyPremiumTierArgs dto, out string error)
		{
			error = null;
			server_battlepass_buyPremiumTierArgs server_battlepass_buyPremiumTierArgs2 = new server_battlepass_buyPremiumTierArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_buyPremiumTierArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_battlepass_buyPremiumTierArgs2.A1 = value2;
			dto = server_battlepass_buyPremiumTierArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_openArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_openArgs dto, out string error)
		{
			error = null;
			server_battlepass_openArgs server_battlepass_openArgs2 = new server_battlepass_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_openArgs2.A0 = value;
			dto = server_battlepass_openArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_replaceDayTaskArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_replaceDayTaskArgs dto, out string error)
		{
			error = null;
			server_battlepass_replaceDayTaskArgs server_battlepass_replaceDayTaskArgs2 = new server_battlepass_replaceDayTaskArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_replaceDayTaskArgs2.A0 = value;
			dto = server_battlepass_replaceDayTaskArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_takeArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_battlepass_takeArgs dto, out string error)
		{
			error = null;
			server_battlepass_takeArgs server_battlepass_takeArgs2 = new server_battlepass_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_battlepass_takeArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_battlepass_takeArgs2.A1 = value2;
			dto = server_battlepass_takeArgs2;
			return true;
		}
	}

	public sealed class server_battlepass_takeAllArgs
	{
		public static bool TryParse(object[] wire, out server_battlepass_takeAllArgs dto, out string error)
		{
			error = null;
			server_battlepass_takeAllArgs server_battlepass_takeAllArgs2 = new server_battlepass_takeAllArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_battlepass_takeAllArgs2;
			return true;
		}
	}

	public sealed class server_blackjack_character_leave_placeArgs
	{
		public static bool TryParse(object[] wire, out server_blackjack_character_leave_placeArgs dto, out string error)
		{
			error = null;
			server_blackjack_character_leave_placeArgs server_blackjack_character_leave_placeArgs2 = new server_blackjack_character_leave_placeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_blackjack_character_leave_placeArgs2;
			return true;
		}
	}

	public sealed class server_blackjack_character_occupy_placeArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public float A5 { get; set; }

		public static bool TryParse(object[] wire, out server_blackjack_character_occupy_placeArgs dto, out string error)
		{
			error = null;
			server_blackjack_character_occupy_placeArgs server_blackjack_character_occupy_placeArgs2 = new server_blackjack_character_occupy_placeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_blackjack_character_occupy_placeArgs2.A5 = value6;
			dto = server_blackjack_character_occupy_placeArgs2;
			return true;
		}
	}

	public sealed class server_blackjack_moveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_blackjack_moveArgs dto, out string error)
		{
			error = null;
			server_blackjack_moveArgs server_blackjack_moveArgs2 = new server_blackjack_moveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_blackjack_moveArgs2.A0 = value;
			dto = server_blackjack_moveArgs2;
			return true;
		}
	}

	public sealed class server_blackjack_setBetArgs
	{
		public long A0 { get; set; }

		public static bool TryParse(object[] wire, out server_blackjack_setBetArgs dto, out string error)
		{
			error = null;
			server_blackjack_setBetArgs server_blackjack_setBetArgs2 = new server_blackjack_setBetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryLong(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_blackjack_setBetArgs2.A0 = value;
			dto = server_blackjack_setBetArgs2;
			return true;
		}
	}

	public sealed class server_buySlotsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_buySlotsArgs dto, out string error)
		{
			error = null;
			server_buySlotsArgs server_buySlotsArgs2 = new server_buySlotsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_buySlotsArgs2.A0 = value;
			dto = server_buySlotsArgs2;
			return true;
		}
	}

	public sealed class server_caches_requestMapArgs
	{
		public static bool TryParse(object[] wire, out server_caches_requestMapArgs dto, out string error)
		{
			error = null;
			server_caches_requestMapArgs server_caches_requestMapArgs2 = new server_caches_requestMapArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_caches_requestMapArgs2;
			return true;
		}
	}

	public sealed class server_cancel_hack_chitokArgs
	{
		public static bool TryParse(object[] wire, out server_cancel_hack_chitokArgs dto, out string error)
		{
			error = null;
			server_cancel_hack_chitokArgs server_cancel_hack_chitokArgs2 = new server_cancel_hack_chitokArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_cancel_hack_chitokArgs2;
			return true;
		}
	}

	public sealed class server_cctv_camShotArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_camShotArgs dto, out string error)
		{
			error = null;
			server_cctv_camShotArgs server_cctv_camShotArgs2 = new server_cctv_camShotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_camShotArgs2.A0 = value;
			dto = server_cctv_camShotArgs2;
			return true;
		}
	}

	public sealed class server_cctv_endSessionArgs
	{
		public static bool TryParse(object[] wire, out server_cctv_endSessionArgs dto, out string error)
		{
			error = null;
			server_cctv_endSessionArgs server_cctv_endSessionArgs2 = new server_cctv_endSessionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_cctv_endSessionArgs2;
			return true;
		}
	}

	public sealed class server_cctv_installCancelArgs
	{
		public static bool TryParse(object[] wire, out server_cctv_installCancelArgs dto, out string error)
		{
			error = null;
			server_cctv_installCancelArgs server_cctv_installCancelArgs2 = new server_cctv_installCancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_cctv_installCancelArgs2;
			return true;
		}
	}

	public sealed class server_cctv_installCompleteArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_installCompleteArgs dto, out string error)
		{
			error = null;
			server_cctv_installCompleteArgs server_cctv_installCompleteArgs2 = new server_cctv_installCompleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_installCompleteArgs2.A0 = value;
			dto = server_cctv_installCompleteArgs2;
			return true;
		}
	}

	public sealed class server_cctv_leftZoneArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_leftZoneArgs dto, out string error)
		{
			error = null;
			server_cctv_leftZoneArgs server_cctv_leftZoneArgs2 = new server_cctv_leftZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_leftZoneArgs2.A0 = value;
			dto = server_cctv_leftZoneArgs2;
			return true;
		}
	}

	public sealed class server_cctv_measureArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_measureArgs dto, out string error)
		{
			error = null;
			server_cctv_measureArgs server_cctv_measureArgs2 = new server_cctv_measureArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_measureArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_cctv_measureArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_cctv_measureArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_cctv_measureArgs2.A3 = value4;
			dto = server_cctv_measureArgs2;
			return true;
		}
	}

	public sealed class server_cctv_refreshSabotageArgs
	{
		public static bool TryParse(object[] wire, out server_cctv_refreshSabotageArgs dto, out string error)
		{
			error = null;
			server_cctv_refreshSabotageArgs server_cctv_refreshSabotageArgs2 = new server_cctv_refreshSabotageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_cctv_refreshSabotageArgs2;
			return true;
		}
	}

	public sealed class server_cctv_sabotageCancelArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_sabotageCancelArgs dto, out string error)
		{
			error = null;
			server_cctv_sabotageCancelArgs server_cctv_sabotageCancelArgs2 = new server_cctv_sabotageCancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_sabotageCancelArgs2.A0 = value;
			dto = server_cctv_sabotageCancelArgs2;
			return true;
		}
	}

	public sealed class server_cctv_sabotageStartArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_sabotageStartArgs dto, out string error)
		{
			error = null;
			server_cctv_sabotageStartArgs server_cctv_sabotageStartArgs2 = new server_cctv_sabotageStartArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_sabotageStartArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_cctv_sabotageStartArgs2.A1 = value2;
			dto = server_cctv_sabotageStartArgs2;
			return true;
		}
	}

	public sealed class server_cctv_wireCutArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_wireCutArgs dto, out string error)
		{
			error = null;
			server_cctv_wireCutArgs server_cctv_wireCutArgs2 = new server_cctv_wireCutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_wireCutArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_cctv_wireCutArgs2.A1 = value2;
			dto = server_cctv_wireCutArgs2;
			return true;
		}
	}

	public sealed class server_cctv_wireReadyArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_cctv_wireReadyArgs dto, out string error)
		{
			error = null;
			server_cctv_wireReadyArgs server_cctv_wireReadyArgs2 = new server_cctv_wireReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_cctv_wireReadyArgs2.A0 = value;
			dto = server_cctv_wireReadyArgs2;
			return true;
		}
	}

	public sealed class server_character_deleteArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_character_deleteArgs dto, out string error)
		{
			error = null;
			server_character_deleteArgs server_character_deleteArgs2 = new server_character_deleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_character_deleteArgs2.A0 = value;
			dto = server_character_deleteArgs2;
			return true;
		}
	}

	public sealed class server_character_tradeArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_character_tradeArgs dto, out string error)
		{
			error = null;
			server_character_tradeArgs server_character_tradeArgs2 = new server_character_tradeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_character_tradeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_character_tradeArgs2.A1 = value;
			dto = server_character_tradeArgs2;
			return true;
		}
	}

	public sealed class server_characterSelector_leaveArgs
	{
		public static bool TryParse(object[] wire, out server_characterSelector_leaveArgs dto, out string error)
		{
			error = null;
			server_characterSelector_leaveArgs server_characterSelector_leaveArgs2 = new server_characterSelector_leaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_characterSelector_leaveArgs2;
			return true;
		}
	}

	public sealed class server_clothes_buyArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public object A4 { get; set; }

		public object A5 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_buyArgs dto, out string error)
		{
			error = null;
			server_clothes_buyArgs server_clothes_buyArgs2 = new server_clothes_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_clothes_buyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_clothes_buyArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			server_clothes_buyArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			server_clothes_buyArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			server_clothes_buyArgs2.A4 = ((wire.Length > 4) ? wire[4] : null);
			server_clothes_buyArgs2.A5 = ((wire.Length > 5) ? wire[5] : null);
			dto = server_clothes_buyArgs2;
			return true;
		}
	}

	public sealed class server_clothes_buyCartArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_buyCartArgs dto, out string error)
		{
			error = null;
			server_clothes_buyCartArgs server_clothes_buyCartArgs2 = new server_clothes_buyCartArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_clothes_buyCartArgs2.A0 = value;
			server_clothes_buyCartArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			if (!TryBool(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_clothes_buyCartArgs2.A2 = value2;
			dto = server_clothes_buyCartArgs2;
			return true;
		}
	}

	public sealed class server_clothes_offsetsArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_offsetsArgs dto, out string error)
		{
			error = null;
			server_clothes_offsetsArgs server_clothes_offsetsArgs2 = new server_clothes_offsetsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_clothes_offsetsArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_clothes_offsetsArgs2;
			return true;
		}
	}

	public sealed class server_clothes_requestDictionaryArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_requestDictionaryArgs dto, out string error)
		{
			error = null;
			server_clothes_requestDictionaryArgs server_clothes_requestDictionaryArgs2 = new server_clothes_requestDictionaryArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_clothes_requestDictionaryArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_clothes_requestDictionaryArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_clothes_requestDictionaryArgs2.A2 = value3;
			dto = server_clothes_requestDictionaryArgs2;
			return true;
		}
	}

	public sealed class server_clothes_requestShopPricesArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_requestShopPricesArgs dto, out string error)
		{
			error = null;
			server_clothes_requestShopPricesArgs server_clothes_requestShopPricesArgs2 = new server_clothes_requestShopPricesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_clothes_requestShopPricesArgs2.A0 = value;
			dto = server_clothes_requestShopPricesArgs2;
			return true;
		}
	}

	public sealed class server_clothes_updateArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_clothes_updateArgs dto, out string error)
		{
			error = null;
			server_clothes_updateArgs server_clothes_updateArgs2 = new server_clothes_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_clothes_updateArgs2.A0 = value;
			dto = server_clothes_updateArgs2;
			return true;
		}
	}

	public sealed class server_clothesEditor_closeArgs
	{
		public static bool TryParse(object[] wire, out server_clothesEditor_closeArgs dto, out string error)
		{
			error = null;
			server_clothesEditor_closeArgs server_clothesEditor_closeArgs2 = new server_clothesEditor_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_clothesEditor_closeArgs2;
			return true;
		}
	}

	public sealed class server_clothesProps_flyArgs
	{
		public static bool TryParse(object[] wire, out server_clothesProps_flyArgs dto, out string error)
		{
			error = null;
			server_clothesProps_flyArgs server_clothesProps_flyArgs2 = new server_clothesProps_flyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_clothesProps_flyArgs2;
			return true;
		}
	}

	public sealed class server_containers_menu_closeArgs
	{
		public static bool TryParse(object[] wire, out server_containers_menu_closeArgs dto, out string error)
		{
			error = null;
			server_containers_menu_closeArgs server_containers_menu_closeArgs2 = new server_containers_menu_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_containers_menu_closeArgs2;
			return true;
		}
	}

	public sealed class server_containers_menu_place_betArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_containers_menu_place_betArgs dto, out string error)
		{
			error = null;
			server_containers_menu_place_betArgs server_containers_menu_place_betArgs2 = new server_containers_menu_place_betArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_containers_menu_place_betArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_containers_menu_place_betArgs2.A1 = value2;
			dto = server_containers_menu_place_betArgs2;
			return true;
		}
	}

	public sealed class server_craft_createArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out server_craft_createArgs dto, out string error)
		{
			error = null;
			server_craft_createArgs server_craft_createArgs2 = new server_craft_createArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_craft_createArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_craft_createArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			server_craft_createArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = server_craft_createArgs2;
			return true;
		}
	}

	public sealed class server_craft_createAmmoArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out server_craft_createAmmoArgs dto, out string error)
		{
			error = null;
			server_craft_createAmmoArgs server_craft_createAmmoArgs2 = new server_craft_createAmmoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_craft_createAmmoArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_craft_createAmmoArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			server_craft_createAmmoArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = server_craft_createAmmoArgs2;
			return true;
		}
	}

	public sealed class server_creator_cancelArgs
	{
		public static bool TryParse(object[] wire, out server_creator_cancelArgs dto, out string error)
		{
			error = null;
			server_creator_cancelArgs server_creator_cancelArgs2 = new server_creator_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_creator_cancelArgs2;
			return true;
		}
	}

	public sealed class server_creator_readyArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_creator_readyArgs dto, out string error)
		{
			error = null;
			server_creator_readyArgs server_creator_readyArgs2 = new server_creator_readyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_creator_readyArgs2.A0 = value;
			dto = server_creator_readyArgs2;
			return true;
		}
	}

	public sealed class server_currencyHudAckArgs
	{
		public static bool TryParse(object[] wire, out server_currencyHudAckArgs dto, out string error)
		{
			error = null;
			server_currencyHudAckArgs server_currencyHudAckArgs2 = new server_currencyHudAckArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_currencyHudAckArgs2;
			return true;
		}
	}

	public sealed class server_custom_buyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public bool A6 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_buyArgs dto, out string error)
		{
			error = null;
			server_custom_buyArgs server_custom_buyArgs2 = new server_custom_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A5 = value6;
			if (!TryBool(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_custom_buyArgs2.A6 = value7;
			dto = server_custom_buyArgs2;
			return true;
		}
	}

	public sealed class server_custom_exitArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_exitArgs dto, out string error)
		{
			error = null;
			server_custom_exitArgs server_custom_exitArgs2 = new server_custom_exitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_exitArgs2.A0 = value;
			dto = server_custom_exitArgs2;
			return true;
		}
	}

	public sealed class server_custom_gosBuyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public bool A6 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_gosBuyArgs dto, out string error)
		{
			error = null;
			server_custom_gosBuyArgs server_custom_gosBuyArgs2 = new server_custom_gosBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A5 = value6;
			if (!TryBool(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_custom_gosBuyArgs2.A6 = value7;
			dto = server_custom_gosBuyArgs2;
			return true;
		}
	}

	public sealed class server_custom_orgBuyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public bool A6 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_orgBuyArgs dto, out string error)
		{
			error = null;
			server_custom_orgBuyArgs server_custom_orgBuyArgs2 = new server_custom_orgBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A5 = value6;
			if (!TryBool(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_custom_orgBuyArgs2.A6 = value7;
			dto = server_custom_orgBuyArgs2;
			return true;
		}
	}

	public sealed class server_custom_repairArgs
	{
		public bool A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_repairArgs dto, out string error)
		{
			error = null;
			server_custom_repairArgs server_custom_repairArgs2 = new server_custom_repairArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_repairArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_custom_repairArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_custom_repairArgs2.A2 = value3;
			dto = server_custom_repairArgs2;
			return true;
		}
	}

	public sealed class server_custom_repairInfoRequestArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public static bool TryParse(object[] wire, out server_custom_repairInfoRequestArgs dto, out string error)
		{
			error = null;
			server_custom_repairInfoRequestArgs server_custom_repairInfoRequestArgs2 = new server_custom_repairInfoRequestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_custom_repairInfoRequestArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_custom_repairInfoRequestArgs2.A1 = value2;
			dto = server_custom_repairInfoRequestArgs2;
			return true;
		}
	}

	public sealed class server_damage_petToPetArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_damage_petToPetArgs dto, out string error)
		{
			error = null;
			server_damage_petToPetArgs server_damage_petToPetArgs2 = new server_damage_petToPetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_damage_petToPetArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_damage_petToPetArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			if (!TryInt(wire, 2, out var value))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_damage_petToPetArgs2.A2 = value;
			dto = server_damage_petToPetArgs2;
			return true;
		}
	}

	public sealed class server_damage_petToPlayerArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_damage_petToPlayerArgs dto, out string error)
		{
			error = null;
			server_damage_petToPlayerArgs server_damage_petToPlayerArgs2 = new server_damage_petToPlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_damage_petToPlayerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_damage_petToPlayerArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			if (!TryInt(wire, 2, out var value))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_damage_petToPlayerArgs2.A2 = value;
			dto = server_damage_petToPlayerArgs2;
			return true;
		}
	}

	public sealed class server_damage_playerToPetArgs
	{
		public object A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_damage_playerToPetArgs dto, out string error)
		{
			error = null;
			server_damage_playerToPetArgs server_damage_playerToPetArgs2 = new server_damage_playerToPetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_damage_playerToPetArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryInt(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_damage_playerToPetArgs2.A1 = value;
			dto = server_damage_playerToPetArgs2;
			return true;
		}
	}

	public sealed class server_damage_PlayerToPlayerArgs
	{
		public object A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public bool A4 { get; set; }

		public bool A5 { get; set; }

		public bool A6 { get; set; }

		public static bool TryParse(object[] wire, out server_damage_PlayerToPlayerArgs dto, out string error)
		{
			error = null;
			server_damage_PlayerToPlayerArgs server_damage_PlayerToPlayerArgs2 = new server_damage_PlayerToPlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 7)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryInt(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A1 = value;
			if (!TryString(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A2 = value2;
			if (!TryInt(wire, 3, out var value3))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A3 = value3;
			if (!TryBool(wire, 4, out var value4))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A4 = value4;
			if (!TryBool(wire, 5, out var value5))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A5 = value5;
			if (!TryBool(wire, 6, out var value6))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_damage_PlayerToPlayerArgs2.A6 = value6;
			dto = server_damage_PlayerToPlayerArgs2;
			return true;
		}
	}

	public sealed class server_damage_vehicleTyrePuncturedArgs
	{
		public object A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_damage_vehicleTyrePuncturedArgs dto, out string error)
		{
			error = null;
			server_damage_vehicleTyrePuncturedArgs server_damage_vehicleTyrePuncturedArgs2 = new server_damage_vehicleTyrePuncturedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_damage_vehicleTyrePuncturedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryInt(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_damage_vehicleTyrePuncturedArgs2.A1 = value;
			if (!TryInt(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_damage_vehicleTyrePuncturedArgs2.A2 = value2;
			dto = server_damage_vehicleTyrePuncturedArgs2;
			return true;
		}
	}

	public sealed class server_death_cancelReviveArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_death_cancelReviveArgs dto, out string error)
		{
			error = null;
			server_death_cancelReviveArgs server_death_cancelReviveArgs2 = new server_death_cancelReviveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_death_cancelReviveArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_death_cancelReviveArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_death_cancelReviveArgs2.A2 = value3;
			dto = server_death_cancelReviveArgs2;
			return true;
		}
	}

	public sealed class server_deathScreen_actionArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_deathScreen_actionArgs dto, out string error)
		{
			error = null;
			server_deathScreen_actionArgs server_deathScreen_actionArgs2 = new server_deathScreen_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_deathScreen_actionArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_deathScreen_actionArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_deathScreen_actionArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_deathScreen_actionArgs2.A3 = value4;
			dto = server_deathScreen_actionArgs2;
			return true;
		}
	}

	public sealed class server_deviceArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_deviceArgs dto, out string error)
		{
			error = null;
			server_deviceArgs server_deviceArgs2 = new server_deviceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_deviceArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_deviceArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_deviceArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_deviceArgs2.A3 = value4;
			dto = server_deviceArgs2;
			return true;
		}
	}

	public sealed class server_donate_buy_charArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buy_charArgs dto, out string error)
		{
			error = null;
			server_donate_buy_charArgs server_donate_buy_charArgs2 = new server_donate_buy_charArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buy_charArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_donate_buy_charArgs2.A1 = value2;
			dto = server_donate_buy_charArgs2;
			return true;
		}
	}

	public sealed class server_donate_buy_clothesArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buy_clothesArgs dto, out string error)
		{
			error = null;
			server_donate_buy_clothesArgs server_donate_buy_clothesArgs2 = new server_donate_buy_clothesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buy_clothesArgs2.A0 = value;
			dto = server_donate_buy_clothesArgs2;
			return true;
		}
	}

	public sealed class server_donate_buy_premiumArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buy_premiumArgs dto, out string error)
		{
			error = null;
			server_donate_buy_premiumArgs server_donate_buy_premiumArgs2 = new server_donate_buy_premiumArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buy_premiumArgs2.A0 = value;
			dto = server_donate_buy_premiumArgs2;
			return true;
		}
	}

	public sealed class server_donate_buy_starterPackArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buy_starterPackArgs dto, out string error)
		{
			error = null;
			server_donate_buy_starterPackArgs server_donate_buy_starterPackArgs2 = new server_donate_buy_starterPackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buy_starterPackArgs2.A0 = value;
			server_donate_buy_starterPackArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			dto = server_donate_buy_starterPackArgs2;
			return true;
		}
	}

	public sealed class server_donate_buySimArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buySimArgs dto, out string error)
		{
			error = null;
			server_donate_buySimArgs server_donate_buySimArgs2 = new server_donate_buySimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_buySimArgs2.A0 = value;
			dto = server_donate_buySimArgs2;
			return true;
		}
	}

	public sealed class server_donate_buyVehNumberArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_buyVehNumberArgs dto, out string error)
		{
			error = null;
			server_donate_buyVehNumberArgs server_donate_buyVehNumberArgs2 = new server_donate_buyVehNumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_donate_buyVehNumberArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_donate_buyVehNumberArgs2;
			return true;
		}
	}

	public sealed class server_donate_changeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_changeArgs dto, out string error)
		{
			error = null;
			server_donate_changeArgs server_donate_changeArgs2 = new server_donate_changeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_changeArgs2.A0 = value;
			dto = server_donate_changeArgs2;
			return true;
		}
	}

	public sealed class server_donate_loadArgs
	{
		public static bool TryParse(object[] wire, out server_donate_loadArgs dto, out string error)
		{
			error = null;
			server_donate_loadArgs server_donate_loadArgs2 = new server_donate_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_donate_loadArgs2;
			return true;
		}
	}

	public sealed class server_donate_roulette_loadArgs
	{
		public static bool TryParse(object[] wire, out server_donate_roulette_loadArgs dto, out string error)
		{
			error = null;
			server_donate_roulette_loadArgs server_donate_roulette_loadArgs2 = new server_donate_roulette_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_donate_roulette_loadArgs2;
			return true;
		}
	}

	public sealed class server_donate_roulette_loadCaseArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donate_roulette_loadCaseArgs dto, out string error)
		{
			error = null;
			server_donate_roulette_loadCaseArgs server_donate_roulette_loadCaseArgs2 = new server_donate_roulette_loadCaseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donate_roulette_loadCaseArgs2.A0 = value;
			dto = server_donate_roulette_loadCaseArgs2;
			return true;
		}
	}

	public sealed class server_donatepack_donateArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donatepack_donateArgs dto, out string error)
		{
			error = null;
			server_donatepack_donateArgs server_donatepack_donateArgs2 = new server_donatepack_donateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donatepack_donateArgs2.A0 = value;
			dto = server_donatepack_donateArgs2;
			return true;
		}
	}

	public sealed class server_donatepack_TCArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_donatepack_TCArgs dto, out string error)
		{
			error = null;
			server_donatepack_TCArgs server_donatepack_TCArgs2 = new server_donatepack_TCArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_donatepack_TCArgs2.A0 = value;
			dto = server_donatepack_TCArgs2;
			return true;
		}
	}

	public sealed class server_doorControlArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_doorControlArgs dto, out string error)
		{
			error = null;
			server_doorControlArgs server_doorControlArgs2 = new server_doorControlArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_doorControlArgs2.A0 = value;
			dto = server_doorControlArgs2;
			return true;
		}
	}

	public sealed class server_drivingSchool_seatedArgs
	{
		public static bool TryParse(object[] wire, out server_drivingSchool_seatedArgs dto, out string error)
		{
			error = null;
			server_drivingSchool_seatedArgs server_drivingSchool_seatedArgs2 = new server_drivingSchool_seatedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_drivingSchool_seatedArgs2;
			return true;
		}
	}

	public sealed class server_drivingSchool_seatFailedArgs
	{
		public static bool TryParse(object[] wire, out server_drivingSchool_seatFailedArgs dto, out string error)
		{
			error = null;
			server_drivingSchool_seatFailedArgs server_drivingSchool_seatFailedArgs2 = new server_drivingSchool_seatFailedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_drivingSchool_seatFailedArgs2;
			return true;
		}
	}

	public sealed class server_drone_detonateArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out server_drone_detonateArgs dto, out string error)
		{
			error = null;
			server_drone_detonateArgs server_drone_detonateArgs2 = new server_drone_detonateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_drone_detonateArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_drone_detonateArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_drone_detonateArgs2.A2 = value3;
			dto = server_drone_detonateArgs2;
			return true;
		}
	}

	public sealed class server_drone_exitArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_drone_exitArgs dto, out string error)
		{
			error = null;
			server_drone_exitArgs server_drone_exitArgs2 = new server_drone_exitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_drone_exitArgs2.A0 = value;
			dto = server_drone_exitArgs2;
			return true;
		}
	}

	public sealed class server_drone_launchArgs
	{
		public static bool TryParse(object[] wire, out server_drone_launchArgs dto, out string error)
		{
			error = null;
			server_drone_launchArgs server_drone_launchArgs2 = new server_drone_launchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_drone_launchArgs2;
			return true;
		}
	}

	public sealed class server_drone_scanArgs
	{
		public static bool TryParse(object[] wire, out server_drone_scanArgs dto, out string error)
		{
			error = null;
			server_drone_scanArgs server_drone_scanArgs2 = new server_drone_scanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_drone_scanArgs2;
			return true;
		}
	}

	public sealed class server_dropeditor_finishArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public float A5 { get; set; }

		public float A6 { get; set; }

		public float A7 { get; set; }

		public static bool TryParse(object[] wire, out server_dropeditor_finishArgs dto, out string error)
		{
			error = null;
			server_dropeditor_finishArgs server_dropeditor_finishArgs2 = new server_dropeditor_finishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 8)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A5 = value6;
			if (!TryFloat(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A6 = value7;
			if (!TryFloat(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			server_dropeditor_finishArgs2.A7 = value8;
			dto = server_dropeditor_finishArgs2;
			return true;
		}
	}

	public sealed class server_editor_saveArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public float A5 { get; set; }

		public static bool TryParse(object[] wire, out server_editor_saveArgs dto, out string error)
		{
			error = null;
			server_editor_saveArgs server_editor_saveArgs2 = new server_editor_saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 6)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_editor_saveArgs2.A5 = value6;
			dto = server_editor_saveArgs2;
			return true;
		}
	}

	public sealed class server_email_confirmArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_email_confirmArgs dto, out string error)
		{
			error = null;
			server_email_confirmArgs server_email_confirmArgs2 = new server_email_confirmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_email_confirmArgs2.A0 = value;
			dto = server_email_confirmArgs2;
			return true;
		}
	}

	public sealed class server_enter_postavka_colshapeArgs
	{
		public static bool TryParse(object[] wire, out server_enter_postavka_colshapeArgs dto, out string error)
		{
			error = null;
			server_enter_postavka_colshapeArgs server_enter_postavka_colshapeArgs2 = new server_enter_postavka_colshapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_enter_postavka_colshapeArgs2;
			return true;
		}
	}

	public sealed class server_events_collectArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_events_collectArgs dto, out string error)
		{
			error = null;
			server_events_collectArgs server_events_collectArgs2 = new server_events_collectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_events_collectArgs2.A0 = value;
			dto = server_events_collectArgs2;
			return true;
		}
	}

	public sealed class server_events_detectedArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_events_detectedArgs dto, out string error)
		{
			error = null;
			server_events_detectedArgs server_events_detectedArgs2 = new server_events_detectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_events_detectedArgs2.A0 = value;
			dto = server_events_detectedArgs2;
			return true;
		}
	}

	public sealed class server_everydayaward_checkboxArgs
	{
		public static bool TryParse(object[] wire, out server_everydayaward_checkboxArgs dto, out string error)
		{
			error = null;
			server_everydayaward_checkboxArgs server_everydayaward_checkboxArgs2 = new server_everydayaward_checkboxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_everydayaward_checkboxArgs2;
			return true;
		}
	}

	public sealed class server_everydayaward_openArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_everydayaward_openArgs dto, out string error)
		{
			error = null;
			server_everydayaward_openArgs server_everydayaward_openArgs2 = new server_everydayaward_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_everydayaward_openArgs2.A0 = value;
			dto = server_everydayaward_openArgs2;
			return true;
		}
	}

	public sealed class server_everydayaward_takeArgs
	{
		public static bool TryParse(object[] wire, out server_everydayaward_takeArgs dto, out string error)
		{
			error = null;
			server_everydayaward_takeArgs server_everydayaward_takeArgs2 = new server_everydayaward_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_everydayaward_takeArgs2;
			return true;
		}
	}

	public sealed class server_exChange_cancelArgs
	{
		public static bool TryParse(object[] wire, out server_exChange_cancelArgs dto, out string error)
		{
			error = null;
			server_exChange_cancelArgs server_exChange_cancelArgs2 = new server_exChange_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_exChange_cancelArgs2;
			return true;
		}
	}

	public sealed class server_exChange_changeDataArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public bool A2 { get; set; }

		public long A3 { get; set; }

		public static bool TryParse(object[] wire, out server_exChange_changeDataArgs dto, out string error)
		{
			error = null;
			server_exChange_changeDataArgs server_exChange_changeDataArgs2 = new server_exChange_changeDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_exChange_changeDataArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_exChange_changeDataArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_exChange_changeDataArgs2.A2 = value3;
			if (!TryLong(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_exChange_changeDataArgs2.A3 = value4;
			dto = server_exChange_changeDataArgs2;
			return true;
		}
	}

	public sealed class server_exChange_successArgs
	{
		public static bool TryParse(object[] wire, out server_exChange_successArgs dto, out string error)
		{
			error = null;
			server_exChange_successArgs server_exChange_successArgs2 = new server_exChange_successArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_exChange_successArgs2;
			return true;
		}
	}

	public sealed class server_exit_postavka_colshapeArgs
	{
		public static bool TryParse(object[] wire, out server_exit_postavka_colshapeArgs dto, out string error)
		{
			error = null;
			server_exit_postavka_colshapeArgs server_exit_postavka_colshapeArgs2 = new server_exit_postavka_colshapeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_exit_postavka_colshapeArgs2;
			return true;
		}
	}

	public sealed class server_familyWarehouse_cargoRefreshArgs
	{
		public static bool TryParse(object[] wire, out server_familyWarehouse_cargoRefreshArgs dto, out string error)
		{
			error = null;
			server_familyWarehouse_cargoRefreshArgs server_familyWarehouse_cargoRefreshArgs2 = new server_familyWarehouse_cargoRefreshArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_familyWarehouse_cargoRefreshArgs2;
			return true;
		}
	}

	public sealed class server_familyWarehouse_cargoTransferArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public bool A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public static bool TryParse(object[] wire, out server_familyWarehouse_cargoTransferArgs dto, out string error)
		{
			error = null;
			server_familyWarehouse_cargoTransferArgs server_familyWarehouse_cargoTransferArgs2 = new server_familyWarehouse_cargoTransferArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_familyWarehouse_cargoTransferArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_familyWarehouse_cargoTransferArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_familyWarehouse_cargoTransferArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_familyWarehouse_cargoTransferArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_familyWarehouse_cargoTransferArgs2.A4 = value5;
			dto = server_familyWarehouse_cargoTransferArgs2;
			return true;
		}
	}

	public sealed class server_familyWarehouse_propertyActionArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_familyWarehouse_propertyActionArgs dto, out string error)
		{
			error = null;
			server_familyWarehouse_propertyActionArgs server_familyWarehouse_propertyActionArgs2 = new server_familyWarehouse_propertyActionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_familyWarehouse_propertyActionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_familyWarehouse_propertyActionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_familyWarehouse_propertyActionArgs2.A2 = value3;
			dto = server_familyWarehouse_propertyActionArgs2;
			return true;
		}
	}

	public sealed class server_familyZoneAttackArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_familyZoneAttackArgs dto, out string error)
		{
			error = null;
			server_familyZoneAttackArgs server_familyZoneAttackArgs2 = new server_familyZoneAttackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_familyZoneAttackArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_familyZoneAttackArgs2;
			return true;
		}
	}

	public sealed class server_familyZoneOpenArgs
	{
		public static bool TryParse(object[] wire, out server_familyZoneOpenArgs dto, out string error)
		{
			error = null;
			server_familyZoneOpenArgs server_familyZoneOpenArgs2 = new server_familyZoneOpenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_familyZoneOpenArgs2;
			return true;
		}
	}

	public sealed class server_fight_openArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_fight_openArgs dto, out string error)
		{
			error = null;
			server_fight_openArgs server_fight_openArgs2 = new server_fight_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fight_openArgs2.A0 = value;
			dto = server_fight_openArgs2;
			return true;
		}
	}

	public sealed class server_fight_player_start_hackArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_fight_player_start_hackArgs dto, out string error)
		{
			error = null;
			server_fight_player_start_hackArgs server_fight_player_start_hackArgs2 = new server_fight_player_start_hackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fight_player_start_hackArgs2.A0 = value;
			dto = server_fight_player_start_hackArgs2;
			return true;
		}
	}

	public sealed class server_fishing_minigame_endArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_fishing_minigame_endArgs dto, out string error)
		{
			error = null;
			server_fishing_minigame_endArgs server_fishing_minigame_endArgs2 = new server_fishing_minigame_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fishing_minigame_endArgs2.A0 = value;
			dto = server_fishing_minigame_endArgs2;
			return true;
		}
	}

	public sealed class server_fishing_store_actionArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_fishing_store_actionArgs dto, out string error)
		{
			error = null;
			server_fishing_store_actionArgs server_fishing_store_actionArgs2 = new server_fishing_store_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fishing_store_actionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fishing_store_actionArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_fishing_store_actionArgs2.A2 = value3;
			dto = server_fishing_store_actionArgs2;
			return true;
		}
	}

	public sealed class server_fortMaterials_radioInputArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_fortMaterials_radioInputArgs dto, out string error)
		{
			error = null;
			server_fortMaterials_radioInputArgs server_fortMaterials_radioInputArgs2 = new server_fortMaterials_radioInputArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fortMaterials_radioInputArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fortMaterials_radioInputArgs2.A1 = value2;
			dto = server_fortMaterials_radioInputArgs2;
			return true;
		}
	}

	public sealed class server_fpsync_updateArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public static bool TryParse(object[] wire, out server_fpsync_updateArgs dto, out string error)
		{
			error = null;
			server_fpsync_updateArgs server_fpsync_updateArgs2 = new server_fpsync_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fpsync_updateArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fpsync_updateArgs2.A1 = value2;
			dto = server_fpsync_updateArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_accessGetBackFamilyHouseArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_accessGetBackFamilyHouseArgs dto, out string error)
		{
			error = null;
			server_frac_main_accessGetBackFamilyHouseArgs server_frac_main_accessGetBackFamilyHouseArgs2 = new server_frac_main_accessGetBackFamilyHouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_accessGetBackFamilyHouseArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_accessLoadGarageIdArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_accessLoadGarageIdArgs dto, out string error)
		{
			error = null;
			server_frac_main_accessLoadGarageIdArgs server_frac_main_accessLoadGarageIdArgs2 = new server_frac_main_accessLoadGarageIdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_accessLoadGarageIdArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_accessLoadPumpingArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_accessLoadPumpingArgs dto, out string error)
		{
			error = null;
			server_frac_main_accessLoadPumpingArgs server_frac_main_accessLoadPumpingArgs2 = new server_frac_main_accessLoadPumpingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_accessLoadPumpingArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_addBoardArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_addBoardArgs dto, out string error)
		{
			error = null;
			server_frac_main_addBoardArgs server_frac_main_addBoardArgs2 = new server_frac_main_addBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_addBoardArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_addBoardArgs2.A1 = value2;
			dto = server_frac_main_addBoardArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_advertisementLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_advertisementLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_advertisementLoadArgs server_frac_main_advertisementLoadArgs2 = new server_frac_main_advertisementLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_advertisementLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_advertisementLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_assignDepartmentArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_assignDepartmentArgs dto, out string error)
		{
			error = null;
			server_frac_main_assignDepartmentArgs server_frac_main_assignDepartmentArgs2 = new server_frac_main_assignDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_assignDepartmentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_assignDepartmentArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_assignDepartmentArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_frac_main_assignDepartmentArgs2.A3 = value4;
			dto = server_frac_main_assignDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_avatarArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_avatarArgs dto, out string error)
		{
			error = null;
			server_frac_main_avatarArgs server_frac_main_avatarArgs2 = new server_frac_main_avatarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_avatarArgs2.A0 = value;
			dto = server_frac_main_avatarArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_balanceActionArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_balanceActionArgs dto, out string error)
		{
			error = null;
			server_frac_main_balanceActionArgs server_frac_main_balanceActionArgs2 = new server_frac_main_balanceActionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_balanceActionArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_balanceActionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_balanceActionArgs2.A2 = value3;
			dto = server_frac_main_balanceActionArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_balanceLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_balanceLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_balanceLoadArgs server_frac_main_balanceLoadArgs2 = new server_frac_main_balanceLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_balanceLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_balanceLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_bizwarCaptureArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_bizwarCaptureArgs dto, out string error)
		{
			error = null;
			server_frac_main_bizwarCaptureArgs server_frac_main_bizwarCaptureArgs2 = new server_frac_main_bizwarCaptureArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_bizwarCaptureArgs2.A0 = value;
			dto = server_frac_main_bizwarCaptureArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_bizwarLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_bizwarLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_bizwarLoadArgs server_frac_main_bizwarLoadArgs2 = new server_frac_main_bizwarLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_bizwarLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_blacklistAddArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_blacklistAddArgs dto, out string error)
		{
			error = null;
			server_frac_main_blacklistAddArgs server_frac_main_blacklistAddArgs2 = new server_frac_main_blacklistAddArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_blacklistAddArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_blacklistAddArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_blacklistAddArgs2.A2 = value3;
			dto = server_frac_main_blacklistAddArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_blacklistLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_blacklistLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_blacklistLoadArgs server_frac_main_blacklistLoadArgs2 = new server_frac_main_blacklistLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_blacklistLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_blacklistLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_blacklistRemoveArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_blacklistRemoveArgs dto, out string error)
		{
			error = null;
			server_frac_main_blacklistRemoveArgs server_frac_main_blacklistRemoveArgs2 = new server_frac_main_blacklistRemoveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_blacklistRemoveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_blacklistRemoveArgs2.A1 = value2;
			dto = server_frac_main_blacklistRemoveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_bonusesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_bonusesLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_bonusesLoadArgs server_frac_main_bonusesLoadArgs2 = new server_frac_main_bonusesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_bonusesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_bonusesLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_bonusPayArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_bonusPayArgs dto, out string error)
		{
			error = null;
			server_frac_main_bonusPayArgs server_frac_main_bonusPayArgs2 = new server_frac_main_bonusPayArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_bonusPayArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_bonusPayArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_bonusPayArgs2.A2 = value3;
			dto = server_frac_main_bonusPayArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_buyUpgrateArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_buyUpgrateArgs dto, out string error)
		{
			error = null;
			server_frac_main_buyUpgrateArgs server_frac_main_buyUpgrateArgs2 = new server_frac_main_buyUpgrateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_buyUpgrateArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_callsAcceptArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_callsAcceptArgs dto, out string error)
		{
			error = null;
			server_frac_main_callsAcceptArgs server_frac_main_callsAcceptArgs2 = new server_frac_main_callsAcceptArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_callsAcceptArgs2.A0 = value;
			dto = server_frac_main_callsAcceptArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_callsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_callsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_callsLoadArgs server_frac_main_callsLoadArgs2 = new server_frac_main_callsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_callsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_camerasLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_camerasLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_camerasLoadArgs server_frac_main_camerasLoadArgs2 = new server_frac_main_camerasLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_camerasLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_captureMapLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_captureMapLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_captureMapLoadArgs server_frac_main_captureMapLoadArgs2 = new server_frac_main_captureMapLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_captureMapLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_clothesDeleteArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_clothesDeleteArgs dto, out string error)
		{
			error = null;
			server_frac_main_clothesDeleteArgs server_frac_main_clothesDeleteArgs2 = new server_frac_main_clothesDeleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_clothesDeleteArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_clothesDeleteArgs2.A1 = value2;
			dto = server_frac_main_clothesDeleteArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_clothesLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_clothesLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_clothesLoadArgs server_frac_main_clothesLoadArgs2 = new server_frac_main_clothesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_clothesLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_clothesSetActiveArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_clothesSetActiveArgs dto, out string error)
		{
			error = null;
			server_frac_main_clothesSetActiveArgs server_frac_main_clothesSetActiveArgs2 = new server_frac_main_clothesSetActiveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_clothesSetActiveArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_clothesSetActiveArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_clothesSetActiveArgs2.A2 = value3;
			dto = server_frac_main_clothesSetActiveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_clothesUpdateArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_clothesUpdateArgs dto, out string error)
		{
			error = null;
			server_frac_main_clothesUpdateArgs server_frac_main_clothesUpdateArgs2 = new server_frac_main_clothesUpdateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_clothesUpdateArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_clothesUpdateArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_clothesUpdateArgs2.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_frac_main_clothesUpdateArgs2.A3 = value4;
			dto = server_frac_main_clothesUpdateArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_contractsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_contractsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_contractsLoadArgs server_frac_main_contractsLoadArgs2 = new server_frac_main_contractsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_contractsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_controlLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_controlLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_controlLoadArgs server_frac_main_controlLoadArgs2 = new server_frac_main_controlLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_controlLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_craftMatrixLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_craftMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_craftMatrixLoadArgs server_frac_main_craftMatrixLoadArgs2 = new server_frac_main_craftMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_craftMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_craftMatrixSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_craftMatrixSaveArgs dto, out string error)
		{
			error = null;
			server_frac_main_craftMatrixSaveArgs server_frac_main_craftMatrixSaveArgs2 = new server_frac_main_craftMatrixSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_craftMatrixSaveArgs2.A0 = value;
			dto = server_frac_main_craftMatrixSaveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_craftMemberMatrixLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_craftMemberMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_craftMemberMatrixLoadArgs server_frac_main_craftMemberMatrixLoadArgs2 = new server_frac_main_craftMemberMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_craftMemberMatrixLoadArgs2.A0 = value;
			dto = server_frac_main_craftMemberMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_createDepartmentArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_createDepartmentArgs dto, out string error)
		{
			error = null;
			server_frac_main_createDepartmentArgs server_frac_main_createDepartmentArgs2 = new server_frac_main_createDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_createDepartmentArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_createDepartmentArgs2.A1 = value2;
			dto = server_frac_main_createDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_createRankArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_createRankArgs dto, out string error)
		{
			error = null;
			server_frac_main_createRankArgs server_frac_main_createRankArgs2 = new server_frac_main_createRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_createRankArgs2.A0 = value;
			dto = server_frac_main_createRankArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_createWeaponKitArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_createWeaponKitArgs dto, out string error)
		{
			error = null;
			server_frac_main_createWeaponKitArgs server_frac_main_createWeaponKitArgs2 = new server_frac_main_createWeaponKitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_createWeaponKitArgs2.A0 = value;
			dto = server_frac_main_createWeaponKitArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_databaseLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_databaseLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_databaseLoadArgs server_frac_main_databaseLoadArgs2 = new server_frac_main_databaseLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_databaseLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_databaseLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_databasePlayerLoadArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_databasePlayerLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_databasePlayerLoadArgs server_frac_main_databasePlayerLoadArgs2 = new server_frac_main_databasePlayerLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_databasePlayerLoadArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_databasePlayerLoadArgs2.A1 = value2;
			dto = server_frac_main_databasePlayerLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_databaseSearchArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_databaseSearchArgs dto, out string error)
		{
			error = null;
			server_frac_main_databaseSearchArgs server_frac_main_databaseSearchArgs2 = new server_frac_main_databaseSearchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_databaseSearchArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_databaseSearchArgs2.A1 = value2;
			dto = server_frac_main_databaseSearchArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_defaultRanksArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_defaultRanksArgs dto, out string error)
		{
			error = null;
			server_frac_main_defaultRanksArgs server_frac_main_defaultRanksArgs2 = new server_frac_main_defaultRanksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_defaultRanksArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_deleteBoardArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_deleteBoardArgs dto, out string error)
		{
			error = null;
			server_frac_main_deleteBoardArgs server_frac_main_deleteBoardArgs2 = new server_frac_main_deleteBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_deleteBoardArgs2.A0 = value;
			dto = server_frac_main_deleteBoardArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_deleteDepartmentArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_deleteDepartmentArgs dto, out string error)
		{
			error = null;
			server_frac_main_deleteDepartmentArgs server_frac_main_deleteDepartmentArgs2 = new server_frac_main_deleteDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_deleteDepartmentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_deleteDepartmentArgs2.A1 = value2;
			dto = server_frac_main_deleteDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_deletePlayerArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_deletePlayerArgs dto, out string error)
		{
			error = null;
			server_frac_main_deletePlayerArgs server_frac_main_deletePlayerArgs2 = new server_frac_main_deletePlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_deletePlayerArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_deletePlayerArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_deletePlayerArgs2.A2 = value3;
			dto = server_frac_main_deletePlayerArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_deliveriesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_deliveriesLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_deliveriesLoadArgs server_frac_main_deliveriesLoadArgs2 = new server_frac_main_deliveriesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_deliveriesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_deliveriesLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_departmentLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_departmentLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_departmentLoadArgs server_frac_main_departmentLoadArgs2 = new server_frac_main_departmentLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_departmentLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_departmentRankAccessLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_departmentRankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_departmentRankAccessLoadArgs server_frac_main_departmentRankAccessLoadArgs2 = new server_frac_main_departmentRankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_departmentRankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_departmentsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_departmentsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_departmentsLoadArgs server_frac_main_departmentsLoadArgs2 = new server_frac_main_departmentsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_departmentsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_disolverArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_disolverArgs dto, out string error)
		{
			error = null;
			server_frac_main_disolverArgs server_frac_main_disolverArgs2 = new server_frac_main_disolverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_disolverArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_dispatcherLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_dispatcherLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_dispatcherLoadArgs server_frac_main_dispatcherLoadArgs2 = new server_frac_main_dispatcherLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_dispatcherLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_dispatcherLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_evacuationArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_evacuationArgs dto, out string error)
		{
			error = null;
			server_frac_main_evacuationArgs server_frac_main_evacuationArgs2 = new server_frac_main_evacuationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_evacuationArgs2.A0 = value;
			dto = server_frac_main_evacuationArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_familyInfoLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_familyInfoLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_familyInfoLoadArgs server_frac_main_familyInfoLoadArgs2 = new server_frac_main_familyInfoLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_familyInfoLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_financingLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_financingLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_financingLoadArgs server_frac_main_financingLoadArgs2 = new server_frac_main_financingLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_financingLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_financingLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_finesIssueArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_finesIssueArgs dto, out string error)
		{
			error = null;
			server_frac_main_finesIssueArgs server_frac_main_finesIssueArgs2 = new server_frac_main_finesIssueArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_finesIssueArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_finesIssueArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_finesIssueArgs2.A2 = value3;
			dto = server_frac_main_finesIssueArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_finesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_finesLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_finesLoadArgs server_frac_main_finesLoadArgs2 = new server_frac_main_finesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_finesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_finesLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_getBoardArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_getBoardArgs dto, out string error)
		{
			error = null;
			server_frac_main_getBoardArgs server_frac_main_getBoardArgs2 = new server_frac_main_getBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_getBoardArgs2.A0 = value;
			dto = server_frac_main_getBoardArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_getFamilyLogoArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_getFamilyLogoArgs dto, out string error)
		{
			error = null;
			server_frac_main_getFamilyLogoArgs server_frac_main_getFamilyLogoArgs2 = new server_frac_main_getFamilyLogoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_getFamilyLogoArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_getLogArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_getLogArgs dto, out string error)
		{
			error = null;
			server_frac_main_getLogArgs server_frac_main_getLogArgs2 = new server_frac_main_getLogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_getLogArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_getLogArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_getLogArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_frac_main_getLogArgs2.A3 = value4;
			dto = server_frac_main_getLogArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_getUpgrateArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_getUpgrateArgs dto, out string error)
		{
			error = null;
			server_frac_main_getUpgrateArgs server_frac_main_getUpgrateArgs2 = new server_frac_main_getUpgrateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_getUpgrateArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_gpsArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_gpsArgs dto, out string error)
		{
			error = null;
			server_frac_main_gpsArgs server_frac_main_gpsArgs2 = new server_frac_main_gpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_gpsArgs2.A0 = value;
			dto = server_frac_main_gpsArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_gunStockMatrixLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_gunStockMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_gunStockMatrixLoadArgs server_frac_main_gunStockMatrixLoadArgs2 = new server_frac_main_gunStockMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_gunStockMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_gunStockMatrixSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_gunStockMatrixSaveArgs dto, out string error)
		{
			error = null;
			server_frac_main_gunStockMatrixSaveArgs server_frac_main_gunStockMatrixSaveArgs2 = new server_frac_main_gunStockMatrixSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_gunStockMatrixSaveArgs2.A0 = value;
			dto = server_frac_main_gunStockMatrixSaveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_gunStockMemberMatrixLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_gunStockMemberMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_gunStockMemberMatrixLoadArgs server_frac_main_gunStockMemberMatrixLoadArgs2 = new server_frac_main_gunStockMemberMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_gunStockMemberMatrixLoadArgs2.A0 = value;
			dto = server_frac_main_gunStockMemberMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_invitePlayerArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_invitePlayerArgs dto, out string error)
		{
			error = null;
			server_frac_main_invitePlayerArgs server_frac_main_invitePlayerArgs2 = new server_frac_main_invitePlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_invitePlayerArgs2.A0 = value;
			dto = server_frac_main_invitePlayerArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_lawsLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_lawsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_lawsLoadArgs server_frac_main_lawsLoadArgs2 = new server_frac_main_lawsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_lawsLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_lawsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_leaveArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_leaveArgs dto, out string error)
		{
			error = null;
			server_frac_main_leaveArgs server_frac_main_leaveArgs2 = new server_frac_main_leaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_leaveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_mainLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_mainLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_mainLoadArgs server_frac_main_mainLoadArgs2 = new server_frac_main_mainLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_mainLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_membersGetDataArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_membersGetDataArgs dto, out string error)
		{
			error = null;
			server_frac_main_membersGetDataArgs server_frac_main_membersGetDataArgs2 = new server_frac_main_membersGetDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_membersGetDataArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_membersGetDataArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_membersGetDataArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_frac_main_membersGetDataArgs2.A3 = value4;
			dto = server_frac_main_membersGetDataArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_membersLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_membersLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_membersLoadArgs server_frac_main_membersLoadArgs2 = new server_frac_main_membersLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_membersLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_missionsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_missionsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_missionsLoadArgs server_frac_main_missionsLoadArgs2 = new server_frac_main_missionsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_missionsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_missionUseArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_missionUseArgs dto, out string error)
		{
			error = null;
			server_frac_main_missionUseArgs server_frac_main_missionUseArgs2 = new server_frac_main_missionUseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_missionUseArgs2.A0 = value;
			dto = server_frac_main_missionUseArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_moduleActionArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_moduleActionArgs dto, out string error)
		{
			error = null;
			server_frac_main_moduleActionArgs server_frac_main_moduleActionArgs2 = new server_frac_main_moduleActionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_moduleActionArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_moduleActionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_moduleActionArgs2.A2 = value3;
			dto = server_frac_main_moduleActionArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_newsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_newsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_newsLoadArgs server_frac_main_newsLoadArgs2 = new server_frac_main_newsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_newsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_perkTreeBuyArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_perkTreeBuyArgs dto, out string error)
		{
			error = null;
			server_frac_main_perkTreeBuyArgs server_frac_main_perkTreeBuyArgs2 = new server_frac_main_perkTreeBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_perkTreeBuyArgs2.A0 = value;
			dto = server_frac_main_perkTreeBuyArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_perkTreeLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_perkTreeLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_perkTreeLoadArgs server_frac_main_perkTreeLoadArgs2 = new server_frac_main_perkTreeLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_perkTreeLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_rankAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_rankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_rankAccessLoadArgs server_frac_main_rankAccessLoadArgs2 = new server_frac_main_rankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_rankAccessLoadArgs2.A0 = value;
			dto = server_frac_main_rankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_removeRankArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_removeRankArgs dto, out string error)
		{
			error = null;
			server_frac_main_removeRankArgs server_frac_main_removeRankArgs2 = new server_frac_main_removeRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_removeRankArgs2.A0 = value;
			dto = server_frac_main_removeRankArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_removeReprimandArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_removeReprimandArgs dto, out string error)
		{
			error = null;
			server_frac_main_removeReprimandArgs server_frac_main_removeReprimandArgs2 = new server_frac_main_removeReprimandArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_removeReprimandArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_removeReprimandArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_removeReprimandArgs2.A2 = value3;
			dto = server_frac_main_removeReprimandArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_reprimandArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_reprimandArgs dto, out string error)
		{
			error = null;
			server_frac_main_reprimandArgs server_frac_main_reprimandArgs2 = new server_frac_main_reprimandArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_reprimandArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_reprimandArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_reprimandArgs2.A2 = value3;
			dto = server_frac_main_reprimandArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_saveFamilySettingsArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_saveFamilySettingsArgs dto, out string error)
		{
			error = null;
			server_frac_main_saveFamilySettingsArgs server_frac_main_saveFamilySettingsArgs2 = new server_frac_main_saveFamilySettingsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_saveFamilySettingsArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_saveLogoArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_saveLogoArgs dto, out string error)
		{
			error = null;
			server_frac_main_saveLogoArgs server_frac_main_saveLogoArgs2 = new server_frac_main_saveLogoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_saveLogoArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_sellCarArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_sellCarArgs dto, out string error)
		{
			error = null;
			server_frac_main_sellCarArgs server_frac_main_sellCarArgs2 = new server_frac_main_sellCarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_sellCarArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setCraftAccessArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_setCraftAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_setCraftAccessArgs server_frac_main_setCraftAccessArgs2 = new server_frac_main_setCraftAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_setCraftAccessArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_setCraftAccessArgs2.A1 = value2;
			dto = server_frac_main_setCraftAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setHouseLockedArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_setHouseLockedArgs dto, out string error)
		{
			error = null;
			server_frac_main_setHouseLockedArgs server_frac_main_setHouseLockedArgs2 = new server_frac_main_setHouseLockedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_setHouseLockedArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setKitsAccessArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_setKitsAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_setKitsAccessArgs server_frac_main_setKitsAccessArgs2 = new server_frac_main_setKitsAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_setKitsAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setLeaderArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_setLeaderArgs dto, out string error)
		{
			error = null;
			server_frac_main_setLeaderArgs server_frac_main_setLeaderArgs2 = new server_frac_main_setLeaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_setLeaderArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setOrgHouseArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_setOrgHouseArgs dto, out string error)
		{
			error = null;
			server_frac_main_setOrgHouseArgs server_frac_main_setOrgHouseArgs2 = new server_frac_main_setOrgHouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_setOrgHouseArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_setPropertyGPSArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_setPropertyGPSArgs dto, out string error)
		{
			error = null;
			server_frac_main_setPropertyGPSArgs server_frac_main_setPropertyGPSArgs2 = new server_frac_main_setPropertyGPSArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_setPropertyGPSArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_stockMemberAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_stockMemberAccessLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_stockMemberAccessLoadArgs server_frac_main_stockMemberAccessLoadArgs2 = new server_frac_main_stockMemberAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_stockMemberAccessLoadArgs2.A0 = value;
			dto = server_frac_main_stockMemberAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_stockMemberAccessSaveArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_stockMemberAccessSaveArgs dto, out string error)
		{
			error = null;
			server_frac_main_stockMemberAccessSaveArgs server_frac_main_stockMemberAccessSaveArgs2 = new server_frac_main_stockMemberAccessSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_stockMemberAccessSaveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_stockMemberAccessSaveArgs2.A1 = value2;
			dto = server_frac_main_stockMemberAccessSaveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_stockRankAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_stockRankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_stockRankAccessLoadArgs server_frac_main_stockRankAccessLoadArgs2 = new server_frac_main_stockRankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_stockRankAccessLoadArgs2.A0 = value;
			dto = server_frac_main_stockRankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_stockRankAccessSaveArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_stockRankAccessSaveArgs dto, out string error)
		{
			error = null;
			server_frac_main_stockRankAccessSaveArgs server_frac_main_stockRankAccessSaveArgs2 = new server_frac_main_stockRankAccessSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_stockRankAccessSaveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_stockRankAccessSaveArgs2.A1 = value2;
			dto = server_frac_main_stockRankAccessSaveArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_storeLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_storeLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_storeLoadArgs server_frac_main_storeLoadArgs2 = new server_frac_main_storeLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_frac_main_storeLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_frac_main_storeLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_swapRanksArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_swapRanksArgs dto, out string error)
		{
			error = null;
			server_frac_main_swapRanksArgs server_frac_main_swapRanksArgs2 = new server_frac_main_swapRanksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_swapRanksArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_swapRanksArgs2.A1 = value2;
			dto = server_frac_main_swapRanksArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_tasksLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_tasksLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_tasksLoadArgs server_frac_main_tasksLoadArgs2 = new server_frac_main_tasksLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_tasksLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_tasksMyLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_tasksMyLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_tasksMyLoadArgs server_frac_main_tasksMyLoadArgs2 = new server_frac_main_tasksMyLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_tasksMyLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_taxationLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_taxationLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_taxationLoadArgs server_frac_main_taxationLoadArgs2 = new server_frac_main_taxationLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_taxationLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateBoardArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateBoardArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateBoardArgs server_frac_main_updateBoardArgs2 = new server_frac_main_updateBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateBoardArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateBoardArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_updateBoardArgs2.A2 = value3;
			dto = server_frac_main_updateBoardArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateCraftEnabledArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateCraftEnabledArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateCraftEnabledArgs server_frac_main_updateCraftEnabledArgs2 = new server_frac_main_updateCraftEnabledArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateCraftEnabledArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateDepartmentArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateDepartmentArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateDepartmentArgs server_frac_main_updateDepartmentArgs2 = new server_frac_main_updateDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateDepartmentRankAccessArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateDepartmentRankAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateDepartmentRankAccessArgs server_frac_main_updateDepartmentRankAccessArgs2 = new server_frac_main_updateDepartmentRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateDepartmentRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateGunStockArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateGunStockArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateGunStockArgs server_frac_main_updateGunStockArgs2 = new server_frac_main_updateGunStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateGunStockArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateKitAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateKitAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateKitAccessArgs server_frac_main_updateKitAccessArgs2 = new server_frac_main_updateKitAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateKitAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateKitAccessArgs2.A1 = value2;
			dto = server_frac_main_updateKitAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateKitNameArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateKitNameArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateKitNameArgs server_frac_main_updateKitNameArgs2 = new server_frac_main_updateKitNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateKitNameArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateKitNameArgs2.A1 = value2;
			dto = server_frac_main_updateKitNameArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateKitWeaponsArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateKitWeaponsArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateKitWeaponsArgs server_frac_main_updateKitWeaponsArgs2 = new server_frac_main_updateKitWeaponsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateKitWeaponsArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateKitWeaponsArgs2.A1 = value2;
			dto = server_frac_main_updateKitWeaponsArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateMemberRankAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateMemberRankAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateMemberRankAccessArgs server_frac_main_updateMemberRankAccessArgs2 = new server_frac_main_updateMemberRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateMemberRankAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateMemberRankAccessArgs2.A1 = value2;
			dto = server_frac_main_updateMemberRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateNameArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateNameArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateNameArgs server_frac_main_updateNameArgs2 = new server_frac_main_updateNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateNameArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updatePlayerRankArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updatePlayerRankArgs dto, out string error)
		{
			error = null;
			server_frac_main_updatePlayerRankArgs server_frac_main_updatePlayerRankArgs2 = new server_frac_main_updatePlayerRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updatePlayerRankArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updatePlayerRankArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_frac_main_updatePlayerRankArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_frac_main_updatePlayerRankArgs2.A3 = value4;
			dto = server_frac_main_updatePlayerRankArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateRankAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateRankAccessArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateRankAccessArgs server_frac_main_updateRankAccessArgs2 = new server_frac_main_updateRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateRankAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateRankAccessArgs2.A1 = value2;
			dto = server_frac_main_updateRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateRankNameArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateRankNameArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateRankNameArgs server_frac_main_updateRankNameArgs2 = new server_frac_main_updateRankNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateRankNameArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateRankNameArgs2.A1 = value2;
			dto = server_frac_main_updateRankNameArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateStockArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateStockArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateStockArgs server_frac_main_updateStockArgs2 = new server_frac_main_updateStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateStockArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateVehicleRankArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_updateVehicleRankArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateVehicleRankArgs server_frac_main_updateVehicleRankArgs2 = new server_frac_main_updateVehicleRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_updateVehicleRankArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_main_updateVehicleRankArgs2.A1 = value2;
			dto = server_frac_main_updateVehicleRankArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_updateWarehouseOpenArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_updateWarehouseOpenArgs dto, out string error)
		{
			error = null;
			server_frac_main_updateWarehouseOpenArgs server_frac_main_updateWarehouseOpenArgs2 = new server_frac_main_updateWarehouseOpenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_updateWarehouseOpenArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_vehiclePercentArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_vehiclePercentArgs dto, out string error)
		{
			error = null;
			server_frac_main_vehiclePercentArgs server_frac_main_vehiclePercentArgs2 = new server_frac_main_vehiclePercentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_vehiclePercentArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_vehicleReturnArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_vehicleReturnArgs dto, out string error)
		{
			error = null;
			server_frac_main_vehicleReturnArgs server_frac_main_vehicleReturnArgs2 = new server_frac_main_vehicleReturnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_vehicleReturnArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_vehiclesLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_vehiclesLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_vehiclesLoadArgs server_frac_main_vehiclesLoadArgs2 = new server_frac_main_vehiclesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_vehiclesLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_vehicleSpawnArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_vehicleSpawnArgs dto, out string error)
		{
			error = null;
			server_frac_main_vehicleSpawnArgs server_frac_main_vehicleSpawnArgs2 = new server_frac_main_vehicleSpawnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_vehicleSpawnArgs2.A0 = value;
			dto = server_frac_main_vehicleSpawnArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_weaponKitLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_main_weaponKitLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_weaponKitLoadArgs server_frac_main_weaponKitLoadArgs2 = new server_frac_main_weaponKitLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_main_weaponKitLoadArgs2.A0 = value;
			dto = server_frac_main_weaponKitLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_main_weaponsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_frac_main_weaponsLoadArgs dto, out string error)
		{
			error = null;
			server_frac_main_weaponsLoadArgs server_frac_main_weaponsLoadArgs2 = new server_frac_main_weaponsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_main_weaponsLoadArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_deleteArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_quickSets_deleteArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_deleteArgs server_frac_quickSets_deleteArgs2 = new server_frac_quickSets_deleteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_quickSets_deleteArgs2.A0 = value;
			dto = server_frac_quickSets_deleteArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_manageArgs
	{
		public static bool TryParse(object[] wire, out server_frac_quickSets_manageArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_manageArgs server_frac_quickSets_manageArgs2 = new server_frac_quickSets_manageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_quickSets_manageArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_openArgs
	{
		public static bool TryParse(object[] wire, out server_frac_quickSets_openArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_openArgs server_frac_quickSets_openArgs2 = new server_frac_quickSets_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_frac_quickSets_openArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_saveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_quickSets_saveArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_saveArgs server_frac_quickSets_saveArgs2 = new server_frac_quickSets_saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_quickSets_saveArgs2.A0 = value;
			dto = server_frac_quickSets_saveArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_quickSets_takeArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_takeArgs server_frac_quickSets_takeArgs2 = new server_frac_quickSets_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_quickSets_takeArgs2.A0 = value;
			dto = server_frac_quickSets_takeArgs2;
			return true;
		}
	}

	public sealed class server_frac_quickSets_toggleArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_quickSets_toggleArgs dto, out string error)
		{
			error = null;
			server_frac_quickSets_toggleArgs server_frac_quickSets_toggleArgs2 = new server_frac_quickSets_toggleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_quickSets_toggleArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_frac_quickSets_toggleArgs2.A1 = value2;
			dto = server_frac_quickSets_toggleArgs2;
			return true;
		}
	}

	public sealed class server_frac_wardrobe_selectArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_frac_wardrobe_selectArgs dto, out string error)
		{
			error = null;
			server_frac_wardrobe_selectArgs server_frac_wardrobe_selectArgs2 = new server_frac_wardrobe_selectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_frac_wardrobe_selectArgs2.A0 = value;
			dto = server_frac_wardrobe_selectArgs2;
			return true;
		}
	}

	public sealed class server_fraction_progress_claimArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_fraction_progress_claimArgs dto, out string error)
		{
			error = null;
			server_fraction_progress_claimArgs server_fraction_progress_claimArgs2 = new server_fraction_progress_claimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fraction_progress_claimArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fraction_progress_claimArgs2.A1 = value2;
			dto = server_fraction_progress_claimArgs2;
			return true;
		}
	}

	public sealed class server_fraction_progress_loadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_fraction_progress_loadArgs dto, out string error)
		{
			error = null;
			server_fraction_progress_loadArgs server_fraction_progress_loadArgs2 = new server_fraction_progress_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_fraction_progress_loadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_fraction_progress_loadArgs2;
			return true;
		}
	}

	public sealed class server_fractions_crafting_doArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_fractions_crafting_doArgs dto, out string error)
		{
			error = null;
			server_fractions_crafting_doArgs server_fractions_crafting_doArgs2 = new server_fractions_crafting_doArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fractions_crafting_doArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fractions_crafting_doArgs2.A1 = value2;
			dto = server_fractions_crafting_doArgs2;
			return true;
		}
	}

	public sealed class server_fractions_throwableDetonateArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public static bool TryParse(object[] wire, out server_fractions_throwableDetonateArgs dto, out string error)
		{
			error = null;
			server_fractions_throwableDetonateArgs server_fractions_throwableDetonateArgs2 = new server_fractions_throwableDetonateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_fractions_throwableDetonateArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_fractions_throwableDetonateArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_fractions_throwableDetonateArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_fractions_throwableDetonateArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_fractions_throwableDetonateArgs2.A4 = value5;
			dto = server_fractions_throwableDetonateArgs2;
			return true;
		}
	}

	public sealed class server_furniture_buyArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out server_furniture_buyArgs dto, out string error)
		{
			error = null;
			server_furniture_buyArgs server_furniture_buyArgs2 = new server_furniture_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_furniture_buyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_furniture_buyArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = server_furniture_buyArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_buyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_buyArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_buyArgs server_gamemenu_inventory_buyArgs2 = new server_gamemenu_inventory_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_buyArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_buyArgs2.A2 = value3;
			dto = server_gamemenu_inventory_buyArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_closeArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_inventory_closeArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_closeArgs server_gamemenu_inventory_closeArgs2 = new server_gamemenu_inventory_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_inventory_closeArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_dropArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_dropArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_dropArgs server_gamemenu_inventory_dropArgs2 = new server_gamemenu_inventory_dropArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_dropArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_dropArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_dropArgs2.A2 = value3;
			dto = server_gamemenu_inventory_dropArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_moveArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_moveArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_moveArgs server_gamemenu_inventory_moveArgs2 = new server_gamemenu_inventory_moveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_moveArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_moveArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_moveArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_moveArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_moveArgs2.A4 = value5;
			dto = server_gamemenu_inventory_moveArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_move_stackArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public int A5 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_move_stackArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_move_stackArgs server_gamemenu_inventory_move_stackArgs2 = new server_gamemenu_inventory_move_stackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_move_stackArgs2.A5 = value6;
			dto = server_gamemenu_inventory_move_stackArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_othercloseArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_inventory_othercloseArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_othercloseArgs server_gamemenu_inventory_othercloseArgs2 = new server_gamemenu_inventory_othercloseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_inventory_othercloseArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_refreshArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_inventory_refreshArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_refreshArgs server_gamemenu_inventory_refreshArgs2 = new server_gamemenu_inventory_refreshArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_inventory_refreshArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_stackArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public int A3 { get; set; }

		public int A4 { get; set; }

		public float A5 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_stackArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_stackArgs server_gamemenu_inventory_stackArgs2 = new server_gamemenu_inventory_stackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A3 = value4;
			if (!TryInt(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A4 = value5;
			if (!TryFloat(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_stackArgs2.A5 = value6;
			dto = server_gamemenu_inventory_stackArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_toputArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_toputArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_toputArgs server_gamemenu_inventory_toputArgs2 = new server_gamemenu_inventory_toputArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_toputArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_toputArgs2.A1 = value2;
			dto = server_gamemenu_inventory_toputArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_tradeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_tradeArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_tradeArgs server_gamemenu_inventory_tradeArgs2 = new server_gamemenu_inventory_tradeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_tradeArgs2.A0 = value;
			dto = server_gamemenu_inventory_tradeArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_tradeMoneyArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_tradeMoneyArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_tradeMoneyArgs server_gamemenu_inventory_tradeMoneyArgs2 = new server_gamemenu_inventory_tradeMoneyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_tradeMoneyArgs2.A0 = value;
			dto = server_gamemenu_inventory_tradeMoneyArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_inventory_useArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_inventory_useArgs dto, out string error)
		{
			error = null;
			server_gamemenu_inventory_useArgs server_gamemenu_inventory_useArgs2 = new server_gamemenu_inventory_useArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_useArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_inventory_useArgs2.A1 = value2;
			dto = server_gamemenu_inventory_useArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_security_changePasswordArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_security_changePasswordArgs dto, out string error)
		{
			error = null;
			server_gamemenu_security_changePasswordArgs server_gamemenu_security_changePasswordArgs2 = new server_gamemenu_security_changePasswordArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_security_changePasswordArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_security_changePasswordArgs2.A1 = value2;
			dto = server_gamemenu_security_changePasswordArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_security_loginHistoryArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_security_loginHistoryArgs dto, out string error)
		{
			error = null;
			server_gamemenu_security_loginHistoryArgs server_gamemenu_security_loginHistoryArgs2 = new server_gamemenu_security_loginHistoryArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_security_loginHistoryArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_security_totpBeginArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_security_totpBeginArgs dto, out string error)
		{
			error = null;
			server_gamemenu_security_totpBeginArgs server_gamemenu_security_totpBeginArgs2 = new server_gamemenu_security_totpBeginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_security_totpBeginArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_security_totpConfirmArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_security_totpConfirmArgs dto, out string error)
		{
			error = null;
			server_gamemenu_security_totpConfirmArgs server_gamemenu_security_totpConfirmArgs2 = new server_gamemenu_security_totpConfirmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_security_totpConfirmArgs2.A0 = value;
			dto = server_gamemenu_security_totpConfirmArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_security_totpDisableArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_gamemenu_security_totpDisableArgs dto, out string error)
		{
			error = null;
			server_gamemenu_security_totpDisableArgs server_gamemenu_security_totpDisableArgs2 = new server_gamemenu_security_totpDisableArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gamemenu_security_totpDisableArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gamemenu_security_totpDisableArgs2.A1 = value2;
			dto = server_gamemenu_security_totpDisableArgs2;
			return true;
		}
	}

	public sealed class server_gamemenu_updatestatsArgs
	{
		public static bool TryParse(object[] wire, out server_gamemenu_updatestatsArgs dto, out string error)
		{
			error = null;
			server_gamemenu_updatestatsArgs server_gamemenu_updatestatsArgs2 = new server_gamemenu_updatestatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_gamemenu_updatestatsArgs2;
			return true;
		}
	}

	public sealed class server_garage_parkingArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_garage_parkingArgs dto, out string error)
		{
			error = null;
			server_garage_parkingArgs server_garage_parkingArgs2 = new server_garage_parkingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_garage_parkingArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_garage_parkingArgs2.A1 = value2;
			dto = server_garage_parkingArgs2;
			return true;
		}
	}

	public sealed class server_garage_parking_openArgs
	{
		public static bool TryParse(object[] wire, out server_garage_parking_openArgs dto, out string error)
		{
			error = null;
			server_garage_parking_openArgs server_garage_parking_openArgs2 = new server_garage_parking_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_garage_parking_openArgs2;
			return true;
		}
	}

	public sealed class server_garage_updateArgs
	{
		public static bool TryParse(object[] wire, out server_garage_updateArgs dto, out string error)
		{
			error = null;
			server_garage_updateArgs server_garage_updateArgs2 = new server_garage_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_garage_updateArgs2;
			return true;
		}
	}

	public sealed class server_gas_station_buy_petrolArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_gas_station_buy_petrolArgs dto, out string error)
		{
			error = null;
			server_gas_station_buy_petrolArgs server_gas_station_buy_petrolArgs2 = new server_gas_station_buy_petrolArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gas_station_buy_petrolArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gas_station_buy_petrolArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_gas_station_buy_petrolArgs2.A2 = value3;
			dto = server_gas_station_buy_petrolArgs2;
			return true;
		}
	}

	public sealed class server_gas_station_buy_productArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_gas_station_buy_productArgs dto, out string error)
		{
			error = null;
			server_gas_station_buy_productArgs server_gas_station_buy_productArgs2 = new server_gas_station_buy_productArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gas_station_buy_productArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_gas_station_buy_productArgs2.A1 = value2;
			dto = server_gas_station_buy_productArgs2;
			return true;
		}
	}

	public sealed class server_GetVehicleCustomizationArgs
	{
		public object A0 { get; set; }

		public float A1 { get; set; }

		public static bool TryParse(object[] wire, out server_GetVehicleCustomizationArgs dto, out string error)
		{
			error = null;
			server_GetVehicleCustomizationArgs server_GetVehicleCustomizationArgs2 = new server_GetVehicleCustomizationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_GetVehicleCustomizationArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryFloat(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_GetVehicleCustomizationArgs2.A1 = value;
			dto = server_GetVehicleCustomizationArgs2;
			return true;
		}
	}

	public sealed class server_gta5devmenustockArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_gta5devmenustockArgs dto, out string error)
		{
			error = null;
			server_gta5devmenustockArgs server_gta5devmenustockArgs2 = new server_gta5devmenustockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_gta5devmenustockArgs2.A0 = value;
			dto = server_gta5devmenustockArgs2;
			return true;
		}
	}

	public sealed class server_halloween_actionArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_halloween_actionArgs dto, out string error)
		{
			error = null;
			server_halloween_actionArgs server_halloween_actionArgs2 = new server_halloween_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_halloween_actionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_halloween_actionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_halloween_actionArgs2.A2 = value3;
			dto = server_halloween_actionArgs2;
			return true;
		}
	}

	public sealed class server_hookahManageArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_hookahManageArgs dto, out string error)
		{
			error = null;
			server_hookahManageArgs server_hookahManageArgs2 = new server_hookahManageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_hookahManageArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_hookahManageArgs2;
			return true;
		}
	}

	public sealed class server_horse_setBetArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_horse_setBetArgs dto, out string error)
		{
			error = null;
			server_horse_setBetArgs server_horse_setBetArgs2 = new server_horse_setBetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_horse_setBetArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_horse_setBetArgs2.A1 = value2;
			dto = server_horse_setBetArgs2;
			return true;
		}
	}

	public sealed class server_horse_SIT_SLOTArgs
	{
		public static bool TryParse(object[] wire, out server_horse_SIT_SLOTArgs dto, out string error)
		{
			error = null;
			server_horse_SIT_SLOTArgs server_horse_SIT_SLOTArgs2 = new server_horse_SIT_SLOTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_horse_SIT_SLOTArgs2;
			return true;
		}
	}

	public sealed class server_horse_TEARS_SLOTArgs
	{
		public static bool TryParse(object[] wire, out server_horse_TEARS_SLOTArgs dto, out string error)
		{
			error = null;
			server_horse_TEARS_SLOTArgs server_horse_TEARS_SLOTArgs2 = new server_horse_TEARS_SLOTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_horse_TEARS_SLOTArgs2;
			return true;
		}
	}

	public sealed class server_house_actionArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_house_actionArgs dto, out string error)
		{
			error = null;
			server_house_actionArgs server_house_actionArgs2 = new server_house_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_actionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_house_actionArgs2.A1 = value2;
			dto = server_house_actionArgs2;
			return true;
		}
	}

	public sealed class server_house_closeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_house_closeArgs dto, out string error)
		{
			error = null;
			server_house_closeArgs server_house_closeArgs2 = new server_house_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_closeArgs2.A0 = value;
			dto = server_house_closeArgs2;
			return true;
		}
	}

	public sealed class server_house_furniture_buyArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out server_house_furniture_buyArgs dto, out string error)
		{
			error = null;
			server_house_furniture_buyArgs server_house_furniture_buyArgs2 = new server_house_furniture_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_house_furniture_buyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_house_furniture_buyArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = server_house_furniture_buyArgs2;
			return true;
		}
	}

	public sealed class server_house_furniture_disableArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_house_furniture_disableArgs dto, out string error)
		{
			error = null;
			server_house_furniture_disableArgs server_house_furniture_disableArgs2 = new server_house_furniture_disableArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_furniture_disableArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_house_furniture_disableArgs2.A1 = value2;
			dto = server_house_furniture_disableArgs2;
			return true;
		}
	}

	public sealed class server_house_furniture_useArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_house_furniture_useArgs dto, out string error)
		{
			error = null;
			server_house_furniture_useArgs server_house_furniture_useArgs2 = new server_house_furniture_useArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_furniture_useArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_house_furniture_useArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_house_furniture_useArgs2.A2 = value3;
			dto = server_house_furniture_useArgs2;
			return true;
		}
	}

	public sealed class server_house_resident_accessArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_house_resident_accessArgs dto, out string error)
		{
			error = null;
			server_house_resident_accessArgs server_house_resident_accessArgs2 = new server_house_resident_accessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_resident_accessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_house_resident_accessArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_house_resident_accessArgs2.A2 = value3;
			dto = server_house_resident_accessArgs2;
			return true;
		}
	}

	public sealed class server_house_resident_dellArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_house_resident_dellArgs dto, out string error)
		{
			error = null;
			server_house_resident_dellArgs server_house_resident_dellArgs2 = new server_house_resident_dellArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_house_resident_dellArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_house_resident_dellArgs2.A1 = value2;
			dto = server_house_resident_dellArgs2;
			return true;
		}
	}

	public sealed class server_houseinfo_actionArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_houseinfo_actionArgs dto, out string error)
		{
			error = null;
			server_houseinfo_actionArgs server_houseinfo_actionArgs2 = new server_houseinfo_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_houseinfo_actionArgs2.A0 = value;
			dto = server_houseinfo_actionArgs2;
			return true;
		}
	}

	public sealed class server_ipad_closeArgs
	{
		public static bool TryParse(object[] wire, out server_ipad_closeArgs dto, out string error)
		{
			error = null;
			server_ipad_closeArgs server_ipad_closeArgs2 = new server_ipad_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_ipad_closeArgs2;
			return true;
		}
	}

	public sealed class server_ipad_openArgs
	{
		public static bool TryParse(object[] wire, out server_ipad_openArgs dto, out string error)
		{
			error = null;
			server_ipad_openArgs server_ipad_openArgs2 = new server_ipad_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_ipad_openArgs2;
			return true;
		}
	}

	public sealed class server_landing_endArgs
	{
		public static bool TryParse(object[] wire, out server_landing_endArgs dto, out string error)
		{
			error = null;
			server_landing_endArgs server_landing_endArgs2 = new server_landing_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_landing_endArgs2;
			return true;
		}
	}

	public sealed class server_landing_sitArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out server_landing_sitArgs dto, out string error)
		{
			error = null;
			server_landing_sitArgs server_landing_sitArgs2 = new server_landing_sitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_landing_sitArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_landing_sitArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_landing_sitArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_landing_sitArgs2.A3 = value4;
			dto = server_landing_sitArgs2;
			return true;
		}
	}

	public sealed class server_LeaveFractionOrgArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_LeaveFractionOrgArgs dto, out string error)
		{
			error = null;
			server_LeaveFractionOrgArgs server_LeaveFractionOrgArgs2 = new server_LeaveFractionOrgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_LeaveFractionOrgArgs2.A0 = value;
			dto = server_LeaveFractionOrgArgs2;
			return true;
		}
	}

	public sealed class server_ls_customs_startArgs
	{
		public static bool TryParse(object[] wire, out server_ls_customs_startArgs dto, out string error)
		{
			error = null;
			server_ls_customs_startArgs server_ls_customs_startArgs2 = new server_ls_customs_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_ls_customs_startArgs2;
			return true;
		}
	}

	public sealed class server_ls_startStreamArgs
	{
		public static bool TryParse(object[] wire, out server_ls_startStreamArgs dto, out string error)
		{
			error = null;
			server_ls_startStreamArgs server_ls_startStreamArgs2 = new server_ls_startStreamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_ls_startStreamArgs2;
			return true;
		}
	}

	public sealed class server_ls_stopStreamArgs
	{
		public static bool TryParse(object[] wire, out server_ls_stopStreamArgs dto, out string error)
		{
			error = null;
			server_ls_stopStreamArgs server_ls_stopStreamArgs2 = new server_ls_stopStreamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_ls_stopStreamArgs2;
			return true;
		}
	}

	public sealed class server_marketPlaceArgs
	{
		public static bool TryParse(object[] wire, out server_marketPlaceArgs dto, out string error)
		{
			error = null;
			server_marketPlaceArgs server_marketPlaceArgs2 = new server_marketPlaceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_marketPlaceArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_actions_testdriveArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_actions_testdriveArgs dto, out string error)
		{
			error = null;
			server_marketPlace_actions_testdriveArgs server_marketPlace_actions_testdriveArgs2 = new server_marketPlace_actions_testdriveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_actions_testdriveArgs2.A0 = value;
			dto = server_marketPlace_actions_testdriveArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_admin_delete_lotArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_admin_delete_lotArgs dto, out string error)
		{
			error = null;
			server_marketPlace_admin_delete_lotArgs server_marketPlace_admin_delete_lotArgs2 = new server_marketPlace_admin_delete_lotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_admin_delete_lotArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_admin_delete_lotArgs2.A1 = value2;
			dto = server_marketPlace_admin_delete_lotArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_auction_setBetArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_auction_setBetArgs dto, out string error)
		{
			error = null;
			server_marketPlace_auction_setBetArgs server_marketPlace_auction_setBetArgs2 = new server_marketPlace_auction_setBetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_auction_setBetArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_auction_setBetArgs2.A1 = value2;
			dto = server_marketPlace_auction_setBetArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_buyArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_buyArgs dto, out string error)
		{
			error = null;
			server_marketPlace_buyArgs server_marketPlace_buyArgs2 = new server_marketPlace_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_buyArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_marketPlace_buyArgs2.A2 = value3;
			dto = server_marketPlace_buyArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_closeAppArgs
	{
		public static bool TryParse(object[] wire, out server_marketPlace_closeAppArgs dto, out string error)
		{
			error = null;
			server_marketPlace_closeAppArgs server_marketPlace_closeAppArgs2 = new server_marketPlace_closeAppArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_marketPlace_closeAppArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_create_lotArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public long A4 { get; set; }

		public int A5 { get; set; }

		public int A6 { get; set; }

		public string A7 { get; set; }

		public string A8 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_create_lotArgs dto, out string error)
		{
			error = null;
			server_marketPlace_create_lotArgs server_marketPlace_create_lotArgs2 = new server_marketPlace_create_lotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 8)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A3 = value4;
			if (!TryLong(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A4 = value5;
			if (!TryInt(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A5 = value6;
			if (!TryInt(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A6 = value7;
			if (!TryString(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			server_marketPlace_create_lotArgs2.A7 = value8;
			server_marketPlace_create_lotArgs2.A8 = ((wire.Length > 8 && wire[8] != null) ? wire[8].ToString() : null);
			dto = server_marketPlace_create_lotArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_delete_lotArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_delete_lotArgs dto, out string error)
		{
			error = null;
			server_marketPlace_delete_lotArgs server_marketPlace_delete_lotArgs2 = new server_marketPlace_delete_lotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_delete_lotArgs2.A0 = value;
			dto = server_marketPlace_delete_lotArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_edit_lotArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public long A3 { get; set; }

		public string A4 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_edit_lotArgs dto, out string error)
		{
			error = null;
			server_marketPlace_edit_lotArgs server_marketPlace_edit_lotArgs2 = new server_marketPlace_edit_lotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_edit_lotArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_edit_lotArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_marketPlace_edit_lotArgs2.A2 = value3;
			if (!TryLong(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_marketPlace_edit_lotArgs2.A3 = value4;
			server_marketPlace_edit_lotArgs2.A4 = ((wire.Length > 4 && wire[4] != null) ? wire[4].ToString() : null);
			dto = server_marketPlace_edit_lotArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_getAdminStatusArgs
	{
		public static bool TryParse(object[] wire, out server_marketPlace_getAdminStatusArgs dto, out string error)
		{
			error = null;
			server_marketPlace_getAdminStatusArgs server_marketPlace_getAdminStatusArgs2 = new server_marketPlace_getAdminStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_marketPlace_getAdminStatusArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_getReportsArgs
	{
		public static bool TryParse(object[] wire, out server_marketPlace_getReportsArgs dto, out string error)
		{
			error = null;
			server_marketPlace_getReportsArgs server_marketPlace_getReportsArgs2 = new server_marketPlace_getReportsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_marketPlace_getReportsArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_markReportProcessedArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_markReportProcessedArgs dto, out string error)
		{
			error = null;
			server_marketPlace_markReportProcessedArgs server_marketPlace_markReportProcessedArgs2 = new server_marketPlace_markReportProcessedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_markReportProcessedArgs2.A0 = value;
			dto = server_marketPlace_markReportProcessedArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_openAppArgs
	{
		public static bool TryParse(object[] wire, out server_marketPlace_openAppArgs dto, out string error)
		{
			error = null;
			server_marketPlace_openAppArgs server_marketPlace_openAppArgs2 = new server_marketPlace_openAppArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_marketPlace_openAppArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_prolongArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_prolongArgs dto, out string error)
		{
			error = null;
			server_marketPlace_prolongArgs server_marketPlace_prolongArgs2 = new server_marketPlace_prolongArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_prolongArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_prolongArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_marketPlace_prolongArgs2.A2 = value3;
			dto = server_marketPlace_prolongArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_reportArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_reportArgs dto, out string error)
		{
			error = null;
			server_marketPlace_reportArgs server_marketPlace_reportArgs2 = new server_marketPlace_reportArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_reportArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_reportArgs2.A1 = value2;
			dto = server_marketPlace_reportArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_requestArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_requestArgs dto, out string error)
		{
			error = null;
			server_marketPlace_requestArgs server_marketPlace_requestArgs2 = new server_marketPlace_requestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_requestArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_requestArgs2.A1 = value2;
			dto = server_marketPlace_requestArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_selectItemArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_selectItemArgs dto, out string error)
		{
			error = null;
			server_marketPlace_selectItemArgs server_marketPlace_selectItemArgs2 = new server_marketPlace_selectItemArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_selectItemArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_selectItemArgs2.A1 = value2;
			dto = server_marketPlace_selectItemArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_set_favouriteArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_set_favouriteArgs dto, out string error)
		{
			error = null;
			server_marketPlace_set_favouriteArgs server_marketPlace_set_favouriteArgs2 = new server_marketPlace_set_favouriteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_set_favouriteArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_set_favouriteArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_marketPlace_set_favouriteArgs2.A2 = value3;
			dto = server_marketPlace_set_favouriteArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_setPageArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_setPageArgs dto, out string error)
		{
			error = null;
			server_marketPlace_setPageArgs server_marketPlace_setPageArgs2 = new server_marketPlace_setPageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_setPageArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_marketPlace_setPageArgs2.A1 = value2;
			dto = server_marketPlace_setPageArgs2;
			return true;
		}
	}

	public sealed class server_marketPlace_unloadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_marketPlace_unloadArgs dto, out string error)
		{
			error = null;
			server_marketPlace_unloadArgs server_marketPlace_unloadArgs2 = new server_marketPlace_unloadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_marketPlace_unloadArgs2.A0 = value;
			dto = server_marketPlace_unloadArgs2;
			return true;
		}
	}

	public sealed class server_matwar_fight_openArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_matwar_fight_openArgs dto, out string error)
		{
			error = null;
			server_matwar_fight_openArgs server_matwar_fight_openArgs2 = new server_matwar_fight_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_matwar_fight_openArgs2.A0 = value;
			dto = server_matwar_fight_openArgs2;
			return true;
		}
	}

	public sealed class server_matWar_fight_player_start_hackArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_matWar_fight_player_start_hackArgs dto, out string error)
		{
			error = null;
			server_matWar_fight_player_start_hackArgs server_matWar_fight_player_start_hackArgs2 = new server_matWar_fight_player_start_hackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_matWar_fight_player_start_hackArgs2.A0 = value;
			dto = server_matWar_fight_player_start_hackArgs2;
			return true;
		}
	}

	public sealed class server_megaphoneArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_megaphoneArgs dto, out string error)
		{
			error = null;
			server_megaphoneArgs server_megaphoneArgs2 = new server_megaphoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_megaphoneArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_megaphoneArgs2.A1 = value;
			dto = server_megaphoneArgs2;
			return true;
		}
	}

	public sealed class server_minigames_crash_betArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_minigames_crash_betArgs dto, out string error)
		{
			error = null;
			server_minigames_crash_betArgs server_minigames_crash_betArgs2 = new server_minigames_crash_betArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_minigames_crash_betArgs2.A0 = value;
			dto = server_minigames_crash_betArgs2;
			return true;
		}
	}

	public sealed class server_minigames_crash_registerArgs
	{
		public static bool TryParse(object[] wire, out server_minigames_crash_registerArgs dto, out string error)
		{
			error = null;
			server_minigames_crash_registerArgs server_minigames_crash_registerArgs2 = new server_minigames_crash_registerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_minigames_crash_registerArgs2;
			return true;
		}
	}

	public sealed class server_minigames_crash_takeArgs
	{
		public static bool TryParse(object[] wire, out server_minigames_crash_takeArgs dto, out string error)
		{
			error = null;
			server_minigames_crash_takeArgs server_minigames_crash_takeArgs2 = new server_minigames_crash_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_minigames_crash_takeArgs2;
			return true;
		}
	}

	public sealed class server_minigames_roulette_betArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_minigames_roulette_betArgs dto, out string error)
		{
			error = null;
			server_minigames_roulette_betArgs server_minigames_roulette_betArgs2 = new server_minigames_roulette_betArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_minigames_roulette_betArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_minigames_roulette_betArgs2.A1 = value2;
			dto = server_minigames_roulette_betArgs2;
			return true;
		}
	}

	public sealed class server_minigames_roulette_registerArgs
	{
		public static bool TryParse(object[] wire, out server_minigames_roulette_registerArgs dto, out string error)
		{
			error = null;
			server_minigames_roulette_registerArgs server_minigames_roulette_registerArgs2 = new server_minigames_roulette_registerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_minigames_roulette_registerArgs2;
			return true;
		}
	}

	public sealed class server_note_createArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_note_createArgs dto, out string error)
		{
			error = null;
			server_note_createArgs server_note_createArgs2 = new server_note_createArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_note_createArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_note_createArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_note_createArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_note_createArgs2.A3 = value4;
			dto = server_note_createArgs2;
			return true;
		}
	}

	public sealed class server_org_create_buyArgs
	{
		public static bool TryParse(object[] wire, out server_org_create_buyArgs dto, out string error)
		{
			error = null;
			server_org_create_buyArgs server_org_create_buyArgs2 = new server_org_create_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_create_buyArgs2;
			return true;
		}
	}

	public sealed class server_org_create_completeArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_create_completeArgs dto, out string error)
		{
			error = null;
			server_org_create_completeArgs server_org_create_completeArgs2 = new server_org_create_completeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_create_completeArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_create_completeArgs2.A1 = value2;
			dto = server_org_create_completeArgs2;
			return true;
		}
	}

	public sealed class server_org_create_createFamilyArgs
	{
		public bool A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public string A4 { get; set; }

		public string A5 { get; set; }

		public string A6 { get; set; }

		public int A7 { get; set; }

		public string A8 { get; set; }

		public static bool TryParse(object[] wire, out server_org_create_createFamilyArgs dto, out string error)
		{
			error = null;
			server_org_create_createFamilyArgs server_org_create_createFamilyArgs2 = new server_org_create_createFamilyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 9)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A3 = value4;
			if (!TryString(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A4 = value5;
			if (!TryString(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A5 = value6;
			if (!TryString(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A6 = value7;
			if (!TryInt(wire, 7, out var value8))
			{
				error = "a7";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A7 = value8;
			if (!TryString(wire, 8, out var value9))
			{
				error = "a8";
				dto = null;
				return false;
			}
			server_org_create_createFamilyArgs2.A8 = value9;
			dto = server_org_create_createFamilyArgs2;
			return true;
		}
	}

	public sealed class server_org_main_accessGetBackFamilyHouseArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_accessGetBackFamilyHouseArgs dto, out string error)
		{
			error = null;
			server_org_main_accessGetBackFamilyHouseArgs server_org_main_accessGetBackFamilyHouseArgs2 = new server_org_main_accessGetBackFamilyHouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_accessGetBackFamilyHouseArgs2;
			return true;
		}
	}

	public sealed class server_org_main_accessLoadGarageIdArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_accessLoadGarageIdArgs dto, out string error)
		{
			error = null;
			server_org_main_accessLoadGarageIdArgs server_org_main_accessLoadGarageIdArgs2 = new server_org_main_accessLoadGarageIdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_accessLoadGarageIdArgs2;
			return true;
		}
	}

	public sealed class server_org_main_accessLoadPumpingArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_accessLoadPumpingArgs dto, out string error)
		{
			error = null;
			server_org_main_accessLoadPumpingArgs server_org_main_accessLoadPumpingArgs2 = new server_org_main_accessLoadPumpingArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_accessLoadPumpingArgs2;
			return true;
		}
	}

	public sealed class server_org_main_addBoardArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_addBoardArgs dto, out string error)
		{
			error = null;
			server_org_main_addBoardArgs server_org_main_addBoardArgs2 = new server_org_main_addBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_addBoardArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_addBoardArgs2.A1 = value2;
			dto = server_org_main_addBoardArgs2;
			return true;
		}
	}

	public sealed class server_org_main_advertisementLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_advertisementLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_advertisementLoadArgs server_org_main_advertisementLoadArgs2 = new server_org_main_advertisementLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_advertisementLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_advertisementLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_assignDepartmentArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_assignDepartmentArgs dto, out string error)
		{
			error = null;
			server_org_main_assignDepartmentArgs server_org_main_assignDepartmentArgs2 = new server_org_main_assignDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_assignDepartmentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_assignDepartmentArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_assignDepartmentArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_main_assignDepartmentArgs2.A3 = value4;
			dto = server_org_main_assignDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_org_main_avatarArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_avatarArgs dto, out string error)
		{
			error = null;
			server_org_main_avatarArgs server_org_main_avatarArgs2 = new server_org_main_avatarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_avatarArgs2.A0 = value;
			dto = server_org_main_avatarArgs2;
			return true;
		}
	}

	public sealed class server_org_main_balanceActionArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_balanceActionArgs dto, out string error)
		{
			error = null;
			server_org_main_balanceActionArgs server_org_main_balanceActionArgs2 = new server_org_main_balanceActionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_balanceActionArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_balanceActionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_balanceActionArgs2.A2 = value3;
			dto = server_org_main_balanceActionArgs2;
			return true;
		}
	}

	public sealed class server_org_main_balanceLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_balanceLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_balanceLoadArgs server_org_main_balanceLoadArgs2 = new server_org_main_balanceLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_balanceLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_balanceLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_blacklistAddArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_blacklistAddArgs dto, out string error)
		{
			error = null;
			server_org_main_blacklistAddArgs server_org_main_blacklistAddArgs2 = new server_org_main_blacklistAddArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_blacklistAddArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_blacklistAddArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_blacklistAddArgs2.A2 = value3;
			dto = server_org_main_blacklistAddArgs2;
			return true;
		}
	}

	public sealed class server_org_main_blacklistLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_blacklistLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_blacklistLoadArgs server_org_main_blacklistLoadArgs2 = new server_org_main_blacklistLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_blacklistLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_blacklistLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_blacklistRemoveArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_blacklistRemoveArgs dto, out string error)
		{
			error = null;
			server_org_main_blacklistRemoveArgs server_org_main_blacklistRemoveArgs2 = new server_org_main_blacklistRemoveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_blacklistRemoveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_blacklistRemoveArgs2.A1 = value2;
			dto = server_org_main_blacklistRemoveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_bonusesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_bonusesLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_bonusesLoadArgs server_org_main_bonusesLoadArgs2 = new server_org_main_bonusesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_bonusesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_bonusesLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_bonusPayArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_bonusPayArgs dto, out string error)
		{
			error = null;
			server_org_main_bonusPayArgs server_org_main_bonusPayArgs2 = new server_org_main_bonusPayArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_bonusPayArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_bonusPayArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_bonusPayArgs2.A2 = value3;
			dto = server_org_main_bonusPayArgs2;
			return true;
		}
	}

	public sealed class server_org_main_buyUpgrateArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_buyUpgrateArgs dto, out string error)
		{
			error = null;
			server_org_main_buyUpgrateArgs server_org_main_buyUpgrateArgs2 = new server_org_main_buyUpgrateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_buyUpgrateArgs2.A0 = value;
			dto = server_org_main_buyUpgrateArgs2;
			return true;
		}
	}

	public sealed class server_org_main_callsAcceptArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_callsAcceptArgs dto, out string error)
		{
			error = null;
			server_org_main_callsAcceptArgs server_org_main_callsAcceptArgs2 = new server_org_main_callsAcceptArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_callsAcceptArgs2;
			return true;
		}
	}

	public sealed class server_org_main_callsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_callsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_callsLoadArgs server_org_main_callsLoadArgs2 = new server_org_main_callsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_callsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_camerasLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_camerasLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_camerasLoadArgs server_org_main_camerasLoadArgs2 = new server_org_main_camerasLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_camerasLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_captureMapLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_captureMapLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_captureMapLoadArgs server_org_main_captureMapLoadArgs2 = new server_org_main_captureMapLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_captureMapLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_contractsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_contractsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_contractsLoadArgs server_org_main_contractsLoadArgs2 = new server_org_main_contractsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_contractsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_controlLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_controlLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_controlLoadArgs server_org_main_controlLoadArgs2 = new server_org_main_controlLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_controlLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_craftMatrixLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_craftMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_craftMatrixLoadArgs server_org_main_craftMatrixLoadArgs2 = new server_org_main_craftMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_craftMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_craftMatrixSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_craftMatrixSaveArgs dto, out string error)
		{
			error = null;
			server_org_main_craftMatrixSaveArgs server_org_main_craftMatrixSaveArgs2 = new server_org_main_craftMatrixSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_craftMatrixSaveArgs2.A0 = value;
			dto = server_org_main_craftMatrixSaveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_craftMemberMatrixLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_craftMemberMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_craftMemberMatrixLoadArgs server_org_main_craftMemberMatrixLoadArgs2 = new server_org_main_craftMemberMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_craftMemberMatrixLoadArgs2.A0 = value;
			dto = server_org_main_craftMemberMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_createDepartmentArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_createDepartmentArgs dto, out string error)
		{
			error = null;
			server_org_main_createDepartmentArgs server_org_main_createDepartmentArgs2 = new server_org_main_createDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_createDepartmentArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_createDepartmentArgs2.A1 = value2;
			dto = server_org_main_createDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_org_main_createRankArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_createRankArgs dto, out string error)
		{
			error = null;
			server_org_main_createRankArgs server_org_main_createRankArgs2 = new server_org_main_createRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_createRankArgs2.A0 = value;
			dto = server_org_main_createRankArgs2;
			return true;
		}
	}

	public sealed class server_org_main_createWeaponKitArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_createWeaponKitArgs dto, out string error)
		{
			error = null;
			server_org_main_createWeaponKitArgs server_org_main_createWeaponKitArgs2 = new server_org_main_createWeaponKitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_createWeaponKitArgs2.A0 = value;
			dto = server_org_main_createWeaponKitArgs2;
			return true;
		}
	}

	public sealed class server_org_main_databaseLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_databaseLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_databaseLoadArgs server_org_main_databaseLoadArgs2 = new server_org_main_databaseLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_databaseLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_databasePlayerLoadArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_databasePlayerLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_databasePlayerLoadArgs server_org_main_databasePlayerLoadArgs2 = new server_org_main_databasePlayerLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_databasePlayerLoadArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_databasePlayerLoadArgs2.A1 = value2;
			dto = server_org_main_databasePlayerLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_databaseSearchArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_databaseSearchArgs dto, out string error)
		{
			error = null;
			server_org_main_databaseSearchArgs server_org_main_databaseSearchArgs2 = new server_org_main_databaseSearchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_databaseSearchArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_databaseSearchArgs2.A1 = value2;
			dto = server_org_main_databaseSearchArgs2;
			return true;
		}
	}

	public sealed class server_org_main_defaultRanksArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_defaultRanksArgs dto, out string error)
		{
			error = null;
			server_org_main_defaultRanksArgs server_org_main_defaultRanksArgs2 = new server_org_main_defaultRanksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_defaultRanksArgs2;
			return true;
		}
	}

	public sealed class server_org_main_deleteBoardArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_deleteBoardArgs dto, out string error)
		{
			error = null;
			server_org_main_deleteBoardArgs server_org_main_deleteBoardArgs2 = new server_org_main_deleteBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_deleteBoardArgs2.A0 = value;
			dto = server_org_main_deleteBoardArgs2;
			return true;
		}
	}

	public sealed class server_org_main_deleteDepartmentArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_deleteDepartmentArgs dto, out string error)
		{
			error = null;
			server_org_main_deleteDepartmentArgs server_org_main_deleteDepartmentArgs2 = new server_org_main_deleteDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_deleteDepartmentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_deleteDepartmentArgs2.A1 = value2;
			dto = server_org_main_deleteDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_org_main_deletePlayerArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_deletePlayerArgs dto, out string error)
		{
			error = null;
			server_org_main_deletePlayerArgs server_org_main_deletePlayerArgs2 = new server_org_main_deletePlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_deletePlayerArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_deletePlayerArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_deletePlayerArgs2.A2 = value3;
			dto = server_org_main_deletePlayerArgs2;
			return true;
		}
	}

	public sealed class server_org_main_deliveriesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_deliveriesLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_deliveriesLoadArgs server_org_main_deliveriesLoadArgs2 = new server_org_main_deliveriesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_deliveriesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_deliveriesLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_departmentLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_departmentLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_departmentLoadArgs server_org_main_departmentLoadArgs2 = new server_org_main_departmentLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_departmentLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_departmentRankAccessLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_departmentRankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_departmentRankAccessLoadArgs server_org_main_departmentRankAccessLoadArgs2 = new server_org_main_departmentRankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_departmentRankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_departmentsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_departmentsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_departmentsLoadArgs server_org_main_departmentsLoadArgs2 = new server_org_main_departmentsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_departmentsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_disolverArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_disolverArgs dto, out string error)
		{
			error = null;
			server_org_main_disolverArgs server_org_main_disolverArgs2 = new server_org_main_disolverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_disolverArgs2;
			return true;
		}
	}

	public sealed class server_org_main_dispatcherLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_dispatcherLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_dispatcherLoadArgs server_org_main_dispatcherLoadArgs2 = new server_org_main_dispatcherLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_dispatcherLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_dispatcherLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_evacuationArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_evacuationArgs dto, out string error)
		{
			error = null;
			server_org_main_evacuationArgs server_org_main_evacuationArgs2 = new server_org_main_evacuationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_evacuationArgs2.A0 = value;
			dto = server_org_main_evacuationArgs2;
			return true;
		}
	}

	public sealed class server_org_main_familyInfoLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_familyInfoLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_familyInfoLoadArgs server_org_main_familyInfoLoadArgs2 = new server_org_main_familyInfoLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_familyInfoLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_financingLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_financingLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_financingLoadArgs server_org_main_financingLoadArgs2 = new server_org_main_financingLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_financingLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_financingLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_finesIssueArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_finesIssueArgs dto, out string error)
		{
			error = null;
			server_org_main_finesIssueArgs server_org_main_finesIssueArgs2 = new server_org_main_finesIssueArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_finesIssueArgs2;
			return true;
		}
	}

	public sealed class server_org_main_finesLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_finesLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_finesLoadArgs server_org_main_finesLoadArgs2 = new server_org_main_finesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_finesLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_finesLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_getBoardArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_getBoardArgs dto, out string error)
		{
			error = null;
			server_org_main_getBoardArgs server_org_main_getBoardArgs2 = new server_org_main_getBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_getBoardArgs2.A0 = value;
			dto = server_org_main_getBoardArgs2;
			return true;
		}
	}

	public sealed class server_org_main_getFamilyLogoArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_getFamilyLogoArgs dto, out string error)
		{
			error = null;
			server_org_main_getFamilyLogoArgs server_org_main_getFamilyLogoArgs2 = new server_org_main_getFamilyLogoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_getFamilyLogoArgs2;
			return true;
		}
	}

	public sealed class server_org_main_getLogArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_getLogArgs dto, out string error)
		{
			error = null;
			server_org_main_getLogArgs server_org_main_getLogArgs2 = new server_org_main_getLogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_getLogArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_getLogArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_getLogArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_main_getLogArgs2.A3 = value4;
			dto = server_org_main_getLogArgs2;
			return true;
		}
	}

	public sealed class server_org_main_getUpgrateArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_getUpgrateArgs dto, out string error)
		{
			error = null;
			server_org_main_getUpgrateArgs server_org_main_getUpgrateArgs2 = new server_org_main_getUpgrateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_getUpgrateArgs2;
			return true;
		}
	}

	public sealed class server_org_main_gpsArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_gpsArgs dto, out string error)
		{
			error = null;
			server_org_main_gpsArgs server_org_main_gpsArgs2 = new server_org_main_gpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_gpsArgs2.A0 = value;
			dto = server_org_main_gpsArgs2;
			return true;
		}
	}

	public sealed class server_org_main_gunStockMatrixLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_gunStockMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_gunStockMatrixLoadArgs server_org_main_gunStockMatrixLoadArgs2 = new server_org_main_gunStockMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_gunStockMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_gunStockMatrixSaveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_gunStockMatrixSaveArgs dto, out string error)
		{
			error = null;
			server_org_main_gunStockMatrixSaveArgs server_org_main_gunStockMatrixSaveArgs2 = new server_org_main_gunStockMatrixSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_gunStockMatrixSaveArgs2.A0 = value;
			dto = server_org_main_gunStockMatrixSaveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_gunStockMemberMatrixLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_gunStockMemberMatrixLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_gunStockMemberMatrixLoadArgs server_org_main_gunStockMemberMatrixLoadArgs2 = new server_org_main_gunStockMemberMatrixLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_gunStockMemberMatrixLoadArgs2.A0 = value;
			dto = server_org_main_gunStockMemberMatrixLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_invitePlayerArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_invitePlayerArgs dto, out string error)
		{
			error = null;
			server_org_main_invitePlayerArgs server_org_main_invitePlayerArgs2 = new server_org_main_invitePlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_invitePlayerArgs2.A0 = value;
			dto = server_org_main_invitePlayerArgs2;
			return true;
		}
	}

	public sealed class server_org_main_lawsLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_lawsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_lawsLoadArgs server_org_main_lawsLoadArgs2 = new server_org_main_lawsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_lawsLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_lawsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_leaveArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_leaveArgs dto, out string error)
		{
			error = null;
			server_org_main_leaveArgs server_org_main_leaveArgs2 = new server_org_main_leaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_leaveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_mainLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_mainLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_mainLoadArgs server_org_main_mainLoadArgs2 = new server_org_main_mainLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_mainLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_membersGetDataArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_membersGetDataArgs dto, out string error)
		{
			error = null;
			server_org_main_membersGetDataArgs server_org_main_membersGetDataArgs2 = new server_org_main_membersGetDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_membersGetDataArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_membersGetDataArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_membersGetDataArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_main_membersGetDataArgs2.A3 = value4;
			dto = server_org_main_membersGetDataArgs2;
			return true;
		}
	}

	public sealed class server_org_main_membersLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_membersLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_membersLoadArgs server_org_main_membersLoadArgs2 = new server_org_main_membersLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_membersLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_missionsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_missionsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_missionsLoadArgs server_org_main_missionsLoadArgs2 = new server_org_main_missionsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_missionsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_missionUseArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_missionUseArgs dto, out string error)
		{
			error = null;
			server_org_main_missionUseArgs server_org_main_missionUseArgs2 = new server_org_main_missionUseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_missionUseArgs2;
			return true;
		}
	}

	public sealed class server_org_main_moduleActionArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_moduleActionArgs dto, out string error)
		{
			error = null;
			server_org_main_moduleActionArgs server_org_main_moduleActionArgs2 = new server_org_main_moduleActionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_moduleActionArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_moduleActionArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_moduleActionArgs2.A2 = value3;
			dto = server_org_main_moduleActionArgs2;
			return true;
		}
	}

	public sealed class server_org_main_newsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_newsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_newsLoadArgs server_org_main_newsLoadArgs2 = new server_org_main_newsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_newsLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_perkTreeBuyArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_perkTreeBuyArgs dto, out string error)
		{
			error = null;
			server_org_main_perkTreeBuyArgs server_org_main_perkTreeBuyArgs2 = new server_org_main_perkTreeBuyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_perkTreeBuyArgs2.A0 = value;
			dto = server_org_main_perkTreeBuyArgs2;
			return true;
		}
	}

	public sealed class server_org_main_perkTreeLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_perkTreeLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_perkTreeLoadArgs server_org_main_perkTreeLoadArgs2 = new server_org_main_perkTreeLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_perkTreeLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_rankAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_rankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_rankAccessLoadArgs server_org_main_rankAccessLoadArgs2 = new server_org_main_rankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_rankAccessLoadArgs2.A0 = value;
			dto = server_org_main_rankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_removeRankArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_removeRankArgs dto, out string error)
		{
			error = null;
			server_org_main_removeRankArgs server_org_main_removeRankArgs2 = new server_org_main_removeRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_removeRankArgs2.A0 = value;
			dto = server_org_main_removeRankArgs2;
			return true;
		}
	}

	public sealed class server_org_main_removeReprimandArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_removeReprimandArgs dto, out string error)
		{
			error = null;
			server_org_main_removeReprimandArgs server_org_main_removeReprimandArgs2 = new server_org_main_removeReprimandArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_removeReprimandArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_removeReprimandArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_removeReprimandArgs2.A2 = value3;
			dto = server_org_main_removeReprimandArgs2;
			return true;
		}
	}

	public sealed class server_org_main_reprimandArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_reprimandArgs dto, out string error)
		{
			error = null;
			server_org_main_reprimandArgs server_org_main_reprimandArgs2 = new server_org_main_reprimandArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_reprimandArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_reprimandArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_reprimandArgs2.A2 = value3;
			dto = server_org_main_reprimandArgs2;
			return true;
		}
	}

	public sealed class server_org_main_saveFamilySettingsArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public string A4 { get; set; }

		public string A5 { get; set; }

		public string A6 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_saveFamilySettingsArgs dto, out string error)
		{
			error = null;
			server_org_main_saveFamilySettingsArgs server_org_main_saveFamilySettingsArgs2 = new server_org_main_saveFamilySettingsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 7)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A3 = value4;
			if (!TryString(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A4 = value5;
			if (!TryString(wire, 5, out var value6))
			{
				error = "a5";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A5 = value6;
			if (!TryString(wire, 6, out var value7))
			{
				error = "a6";
				dto = null;
				return false;
			}
			server_org_main_saveFamilySettingsArgs2.A6 = value7;
			dto = server_org_main_saveFamilySettingsArgs2;
			return true;
		}
	}

	public sealed class server_org_main_saveLogoArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_saveLogoArgs dto, out string error)
		{
			error = null;
			server_org_main_saveLogoArgs server_org_main_saveLogoArgs2 = new server_org_main_saveLogoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_saveLogoArgs2.A0 = value;
			dto = server_org_main_saveLogoArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setCraftAccessArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setCraftAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_setCraftAccessArgs server_org_main_setCraftAccessArgs2 = new server_org_main_setCraftAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setCraftAccessArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_setCraftAccessArgs2.A1 = value2;
			dto = server_org_main_setCraftAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setHouseLockedArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setHouseLockedArgs dto, out string error)
		{
			error = null;
			server_org_main_setHouseLockedArgs server_org_main_setHouseLockedArgs2 = new server_org_main_setHouseLockedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setHouseLockedArgs2.A0 = value;
			dto = server_org_main_setHouseLockedArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setKitsAccessArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setKitsAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_setKitsAccessArgs server_org_main_setKitsAccessArgs2 = new server_org_main_setKitsAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setKitsAccessArgs2.A0 = value;
			dto = server_org_main_setKitsAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setLeaderArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setLeaderArgs dto, out string error)
		{
			error = null;
			server_org_main_setLeaderArgs server_org_main_setLeaderArgs2 = new server_org_main_setLeaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setLeaderArgs2.A0 = value;
			dto = server_org_main_setLeaderArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setOrgHouseArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setOrgHouseArgs dto, out string error)
		{
			error = null;
			server_org_main_setOrgHouseArgs server_org_main_setOrgHouseArgs2 = new server_org_main_setOrgHouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setOrgHouseArgs2.A0 = value;
			dto = server_org_main_setOrgHouseArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setPropertyAccessArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_setPropertyAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_setPropertyAccessArgs server_org_main_setPropertyAccessArgs2 = new server_org_main_setPropertyAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_setPropertyAccessArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_setPropertyAccessArgs2.A1 = value2;
			dto = server_org_main_setPropertyAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_setPropertyGPSArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_setPropertyGPSArgs dto, out string error)
		{
			error = null;
			server_org_main_setPropertyGPSArgs server_org_main_setPropertyGPSArgs2 = new server_org_main_setPropertyGPSArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_setPropertyGPSArgs2;
			return true;
		}
	}

	public sealed class server_org_main_stockMemberAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_stockMemberAccessLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_stockMemberAccessLoadArgs server_org_main_stockMemberAccessLoadArgs2 = new server_org_main_stockMemberAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_stockMemberAccessLoadArgs2.A0 = value;
			dto = server_org_main_stockMemberAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_stockMemberAccessSaveArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_stockMemberAccessSaveArgs dto, out string error)
		{
			error = null;
			server_org_main_stockMemberAccessSaveArgs server_org_main_stockMemberAccessSaveArgs2 = new server_org_main_stockMemberAccessSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_stockMemberAccessSaveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_stockMemberAccessSaveArgs2.A1 = value2;
			dto = server_org_main_stockMemberAccessSaveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_stockRankAccessLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_stockRankAccessLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_stockRankAccessLoadArgs server_org_main_stockRankAccessLoadArgs2 = new server_org_main_stockRankAccessLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_stockRankAccessLoadArgs2.A0 = value;
			dto = server_org_main_stockRankAccessLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_stockRankAccessSaveArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_stockRankAccessSaveArgs dto, out string error)
		{
			error = null;
			server_org_main_stockRankAccessSaveArgs server_org_main_stockRankAccessSaveArgs2 = new server_org_main_stockRankAccessSaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_stockRankAccessSaveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_stockRankAccessSaveArgs2.A1 = value2;
			dto = server_org_main_stockRankAccessSaveArgs2;
			return true;
		}
	}

	public sealed class server_org_main_storeLoadArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_storeLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_storeLoadArgs server_org_main_storeLoadArgs2 = new server_org_main_storeLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_org_main_storeLoadArgs2.A0 = ((wire.Length != 0 && wire[0] != null) ? wire[0].ToString() : null);
			dto = server_org_main_storeLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_swapRanksArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_swapRanksArgs dto, out string error)
		{
			error = null;
			server_org_main_swapRanksArgs server_org_main_swapRanksArgs2 = new server_org_main_swapRanksArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_swapRanksArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_swapRanksArgs2.A1 = value2;
			dto = server_org_main_swapRanksArgs2;
			return true;
		}
	}

	public sealed class server_org_main_tasksLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_tasksLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_tasksLoadArgs server_org_main_tasksLoadArgs2 = new server_org_main_tasksLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_tasksLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_tasksMyLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_tasksMyLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_tasksMyLoadArgs server_org_main_tasksMyLoadArgs2 = new server_org_main_tasksMyLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_tasksMyLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_taxationLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_taxationLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_taxationLoadArgs server_org_main_taxationLoadArgs2 = new server_org_main_taxationLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_taxationLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateBoardArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateBoardArgs dto, out string error)
		{
			error = null;
			server_org_main_updateBoardArgs server_org_main_updateBoardArgs2 = new server_org_main_updateBoardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateBoardArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateBoardArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_updateBoardArgs2.A2 = value3;
			dto = server_org_main_updateBoardArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateCraftEnabledArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateCraftEnabledArgs dto, out string error)
		{
			error = null;
			server_org_main_updateCraftEnabledArgs server_org_main_updateCraftEnabledArgs2 = new server_org_main_updateCraftEnabledArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateCraftEnabledArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateDepartmentArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateDepartmentArgs dto, out string error)
		{
			error = null;
			server_org_main_updateDepartmentArgs server_org_main_updateDepartmentArgs2 = new server_org_main_updateDepartmentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateDepartmentArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateDepartmentRankAccessArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateDepartmentRankAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_updateDepartmentRankAccessArgs server_org_main_updateDepartmentRankAccessArgs2 = new server_org_main_updateDepartmentRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateDepartmentRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateGunStockArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateGunStockArgs dto, out string error)
		{
			error = null;
			server_org_main_updateGunStockArgs server_org_main_updateGunStockArgs2 = new server_org_main_updateGunStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateGunStockArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateKitAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateKitAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_updateKitAccessArgs server_org_main_updateKitAccessArgs2 = new server_org_main_updateKitAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateKitAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateKitAccessArgs2.A1 = value2;
			dto = server_org_main_updateKitAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateKitNameArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateKitNameArgs dto, out string error)
		{
			error = null;
			server_org_main_updateKitNameArgs server_org_main_updateKitNameArgs2 = new server_org_main_updateKitNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateKitNameArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateKitNameArgs2.A1 = value2;
			dto = server_org_main_updateKitNameArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateKitWeaponsArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateKitWeaponsArgs dto, out string error)
		{
			error = null;
			server_org_main_updateKitWeaponsArgs server_org_main_updateKitWeaponsArgs2 = new server_org_main_updateKitWeaponsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateKitWeaponsArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateKitWeaponsArgs2.A1 = value2;
			dto = server_org_main_updateKitWeaponsArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateMemberRankAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateMemberRankAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_updateMemberRankAccessArgs server_org_main_updateMemberRankAccessArgs2 = new server_org_main_updateMemberRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateMemberRankAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateMemberRankAccessArgs2.A1 = value2;
			dto = server_org_main_updateMemberRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateNameArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateNameArgs dto, out string error)
		{
			error = null;
			server_org_main_updateNameArgs server_org_main_updateNameArgs2 = new server_org_main_updateNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateNameArgs2.A0 = value;
			dto = server_org_main_updateNameArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updatePlayerRankArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updatePlayerRankArgs dto, out string error)
		{
			error = null;
			server_org_main_updatePlayerRankArgs server_org_main_updatePlayerRankArgs2 = new server_org_main_updatePlayerRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updatePlayerRankArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updatePlayerRankArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_org_main_updatePlayerRankArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_org_main_updatePlayerRankArgs2.A3 = value4;
			dto = server_org_main_updatePlayerRankArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateRankAccessArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateRankAccessArgs dto, out string error)
		{
			error = null;
			server_org_main_updateRankAccessArgs server_org_main_updateRankAccessArgs2 = new server_org_main_updateRankAccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateRankAccessArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateRankAccessArgs2.A1 = value2;
			dto = server_org_main_updateRankAccessArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateRankNameArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateRankNameArgs dto, out string error)
		{
			error = null;
			server_org_main_updateRankNameArgs server_org_main_updateRankNameArgs2 = new server_org_main_updateRankNameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateRankNameArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateRankNameArgs2.A1 = value2;
			dto = server_org_main_updateRankNameArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateStockArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateStockArgs dto, out string error)
		{
			error = null;
			server_org_main_updateStockArgs server_org_main_updateStockArgs2 = new server_org_main_updateStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateStockArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateVehicleRankArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_updateVehicleRankArgs dto, out string error)
		{
			error = null;
			server_org_main_updateVehicleRankArgs server_org_main_updateVehicleRankArgs2 = new server_org_main_updateVehicleRankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_updateVehicleRankArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_updateVehicleRankArgs2.A1 = value2;
			dto = server_org_main_updateVehicleRankArgs2;
			return true;
		}
	}

	public sealed class server_org_main_updateWarehouseOpenArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_updateWarehouseOpenArgs dto, out string error)
		{
			error = null;
			server_org_main_updateWarehouseOpenArgs server_org_main_updateWarehouseOpenArgs2 = new server_org_main_updateWarehouseOpenArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_updateWarehouseOpenArgs2;
			return true;
		}
	}

	public sealed class server_org_main_vehiclePercentArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_vehiclePercentArgs dto, out string error)
		{
			error = null;
			server_org_main_vehiclePercentArgs server_org_main_vehiclePercentArgs2 = new server_org_main_vehiclePercentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_vehiclePercentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_org_main_vehiclePercentArgs2.A1 = value2;
			dto = server_org_main_vehiclePercentArgs2;
			return true;
		}
	}

	public sealed class server_org_main_vehicleReturnArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_vehicleReturnArgs dto, out string error)
		{
			error = null;
			server_org_main_vehicleReturnArgs server_org_main_vehicleReturnArgs2 = new server_org_main_vehicleReturnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_vehicleReturnArgs2.A0 = value;
			dto = server_org_main_vehicleReturnArgs2;
			return true;
		}
	}

	public sealed class server_org_main_vehiclesLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_vehiclesLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_vehiclesLoadArgs server_org_main_vehiclesLoadArgs2 = new server_org_main_vehiclesLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_vehiclesLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_vehicleSpawnArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_vehicleSpawnArgs dto, out string error)
		{
			error = null;
			server_org_main_vehicleSpawnArgs server_org_main_vehicleSpawnArgs2 = new server_org_main_vehicleSpawnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_vehicleSpawnArgs2.A0 = value;
			dto = server_org_main_vehicleSpawnArgs2;
			return true;
		}
	}

	public sealed class server_org_main_weaponKitLoadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_org_main_weaponKitLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_weaponKitLoadArgs server_org_main_weaponKitLoadArgs2 = new server_org_main_weaponKitLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_org_main_weaponKitLoadArgs2.A0 = value;
			dto = server_org_main_weaponKitLoadArgs2;
			return true;
		}
	}

	public sealed class server_org_main_weaponsLoadArgs
	{
		public static bool TryParse(object[] wire, out server_org_main_weaponsLoadArgs dto, out string error)
		{
			error = null;
			server_org_main_weaponsLoadArgs server_org_main_weaponsLoadArgs2 = new server_org_main_weaponsLoadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_org_main_weaponsLoadArgs2;
			return true;
		}
	}

	public sealed class server_parachute_stateArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_parachute_stateArgs dto, out string error)
		{
			error = null;
			server_parachute_stateArgs server_parachute_stateArgs2 = new server_parachute_stateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_parachute_stateArgs2.A0 = value;
			dto = server_parachute_stateArgs2;
			return true;
		}
	}

	public sealed class server_pet_dellballArgs
	{
		public object A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out server_pet_dellballArgs dto, out string error)
		{
			error = null;
			server_pet_dellballArgs server_pet_dellballArgs2 = new server_pet_dellballArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_pet_dellballArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryFloat(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_pet_dellballArgs2.A1 = value;
			if (!TryFloat(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_pet_dellballArgs2.A2 = value2;
			if (!TryFloat(wire, 3, out var value3))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_pet_dellballArgs2.A3 = value3;
			dto = server_pet_dellballArgs2;
			return true;
		}
	}

	public sealed class server_pet_getBallArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_pet_getBallArgs dto, out string error)
		{
			error = null;
			server_pet_getBallArgs server_pet_getBallArgs2 = new server_pet_getBallArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_pet_getBallArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_pet_getBallArgs2;
			return true;
		}
	}

	public sealed class server_pet_setEatArgs
	{
		public static bool TryParse(object[] wire, out server_pet_setEatArgs dto, out string error)
		{
			error = null;
			server_pet_setEatArgs server_pet_setEatArgs2 = new server_pet_setEatArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_pet_setEatArgs2;
			return true;
		}
	}

	public sealed class server_pet_sniffArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_pet_sniffArgs dto, out string error)
		{
			error = null;
			server_pet_sniffArgs server_pet_sniffArgs2 = new server_pet_sniffArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_pet_sniffArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_pet_sniffArgs2;
			return true;
		}
	}

	public sealed class server_pet_toposArgs
	{
		public static bool TryParse(object[] wire, out server_pet_toposArgs dto, out string error)
		{
			error = null;
			server_pet_toposArgs server_pet_toposArgs2 = new server_pet_toposArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_pet_toposArgs2;
			return true;
		}
	}

	public sealed class server_pet_updateDimArgs
	{
		public static bool TryParse(object[] wire, out server_pet_updateDimArgs dto, out string error)
		{
			error = null;
			server_pet_updateDimArgs server_pet_updateDimArgs2 = new server_pet_updateDimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_pet_updateDimArgs2;
			return true;
		}
	}

	public sealed class server_petshop_buyArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_petshop_buyArgs dto, out string error)
		{
			error = null;
			server_petshop_buyArgs server_petshop_buyArgs2 = new server_petshop_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_petshop_buyArgs2.A0 = value;
			dto = server_petshop_buyArgs2;
			return true;
		}
	}

	public sealed class server_phone_addBlackListArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_addBlackListArgs dto, out string error)
		{
			error = null;
			server_phone_addBlackListArgs server_phone_addBlackListArgs2 = new server_phone_addBlackListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_addBlackListArgs2.A0 = value;
			dto = server_phone_addBlackListArgs2;
			return true;
		}
	}

	public sealed class server_phone_addContactArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_addContactArgs dto, out string error)
		{
			error = null;
			server_phone_addContactArgs server_phone_addContactArgs2 = new server_phone_addContactArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_addContactArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_addContactArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_addContactArgs2.A2 = value3;
			dto = server_phone_addContactArgs2;
			return true;
		}
	}

	public sealed class server_phone_addGalleryArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_addGalleryArgs dto, out string error)
		{
			error = null;
			server_phone_addGalleryArgs server_phone_addGalleryArgs2 = new server_phone_addGalleryArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_addGalleryArgs2.A0 = value;
			dto = server_phone_addGalleryArgs2;
			return true;
		}
	}

	public sealed class server_phone_addNewsArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_addNewsArgs dto, out string error)
		{
			error = null;
			server_phone_addNewsArgs server_phone_addNewsArgs2 = new server_phone_addNewsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_addNewsArgs2.A0 = value;
			server_phone_addNewsArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			if (!TryInt(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_addNewsArgs2.A2 = value2;
			if (!TryBool(wire, 3, out var value3))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_phone_addNewsArgs2.A3 = value3;
			dto = server_phone_addNewsArgs2;
			return true;
		}
	}

	public sealed class server_phone_animArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_animArgs dto, out string error)
		{
			error = null;
			server_phone_animArgs server_phone_animArgs2 = new server_phone_animArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_animArgs2.A0 = value;
			dto = server_phone_animArgs2;
			return true;
		}
	}

	public sealed class server_phone_atm_extraChargeArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_atm_extraChargeArgs dto, out string error)
		{
			error = null;
			server_phone_atm_extraChargeArgs server_phone_atm_extraChargeArgs2 = new server_phone_atm_extraChargeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_atm_extraChargeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_atm_extraChargeArgs2.A1 = value2;
			dto = server_phone_atm_extraChargeArgs2;
			return true;
		}
	}

	public sealed class server_phone_atm_loadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_atm_loadArgs dto, out string error)
		{
			error = null;
			server_phone_atm_loadArgs server_phone_atm_loadArgs2 = new server_phone_atm_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_atm_loadArgs2.A0 = value;
			dto = server_phone_atm_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_atm_loadStatsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_atm_loadStatsArgs dto, out string error)
		{
			error = null;
			server_phone_atm_loadStatsArgs server_phone_atm_loadStatsArgs2 = new server_phone_atm_loadStatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_atm_loadStatsArgs2.A0 = value;
			dto = server_phone_atm_loadStatsArgs2;
			return true;
		}
	}

	public sealed class server_phone_atm_moneyOperationArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_atm_moneyOperationArgs dto, out string error)
		{
			error = null;
			server_phone_atm_moneyOperationArgs server_phone_atm_moneyOperationArgs2 = new server_phone_atm_moneyOperationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_atm_moneyOperationArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_atm_moneyOperationArgs2.A1 = value2;
			dto = server_phone_atm_moneyOperationArgs2;
			return true;
		}
	}

	public sealed class server_phone_atm_sellArgs
	{
		public static bool TryParse(object[] wire, out server_phone_atm_sellArgs dto, out string error)
		{
			error = null;
			server_phone_atm_sellArgs server_phone_atm_sellArgs2 = new server_phone_atm_sellArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_atm_sellArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_addOrderArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_addOrderArgs dto, out string error)
		{
			error = null;
			server_phone_business_addOrderArgs server_phone_business_addOrderArgs2 = new server_phone_business_addOrderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_addOrderArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_business_addOrderArgs2.A1 = value2;
			dto = server_phone_business_addOrderArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_cancelOrderArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_cancelOrderArgs dto, out string error)
		{
			error = null;
			server_phone_business_cancelOrderArgs server_phone_business_cancelOrderArgs2 = new server_phone_business_cancelOrderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_cancelOrderArgs2.A0 = value;
			dto = server_phone_business_cancelOrderArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_extraChargeArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_extraChargeArgs dto, out string error)
		{
			error = null;
			server_phone_business_extraChargeArgs server_phone_business_extraChargeArgs2 = new server_phone_business_extraChargeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_extraChargeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_business_extraChargeArgs2.A1 = value2;
			dto = server_phone_business_extraChargeArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_loadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_loadArgs dto, out string error)
		{
			error = null;
			server_phone_business_loadArgs server_phone_business_loadArgs2 = new server_phone_business_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_loadArgs2.A0 = value;
			dto = server_phone_business_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_loadHistoryPageArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_loadHistoryPageArgs dto, out string error)
		{
			error = null;
			server_phone_business_loadHistoryPageArgs server_phone_business_loadHistoryPageArgs2 = new server_phone_business_loadHistoryPageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_loadHistoryPageArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_business_loadHistoryPageArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_business_loadHistoryPageArgs2.A2 = value3;
			dto = server_phone_business_loadHistoryPageArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_loadStatsArgs
	{
		public static bool TryParse(object[] wire, out server_phone_business_loadStatsArgs dto, out string error)
		{
			error = null;
			server_phone_business_loadStatsArgs server_phone_business_loadStatsArgs2 = new server_phone_business_loadStatsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_business_loadStatsArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_maxProductsArgs
	{
		public static bool TryParse(object[] wire, out server_phone_business_maxProductsArgs dto, out string error)
		{
			error = null;
			server_phone_business_maxProductsArgs server_phone_business_maxProductsArgs2 = new server_phone_business_maxProductsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_business_maxProductsArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_moneyOperationArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_business_moneyOperationArgs dto, out string error)
		{
			error = null;
			server_phone_business_moneyOperationArgs server_phone_business_moneyOperationArgs2 = new server_phone_business_moneyOperationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_business_moneyOperationArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_business_moneyOperationArgs2.A1 = value2;
			dto = server_phone_business_moneyOperationArgs2;
			return true;
		}
	}

	public sealed class server_phone_business_sellArgs
	{
		public static bool TryParse(object[] wire, out server_phone_business_sellArgs dto, out string error)
		{
			error = null;
			server_phone_business_sellArgs server_phone_business_sellArgs2 = new server_phone_business_sellArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_business_sellArgs2;
			return true;
		}
	}

	public sealed class server_phone_callArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_callArgs dto, out string error)
		{
			error = null;
			server_phone_callArgs server_phone_callArgs2 = new server_phone_callArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_callArgs2.A0 = value;
			dto = server_phone_callArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_callContextArgs
	{
		public static bool TryParse(object[] wire, out server_phone_cars_callContextArgs dto, out string error)
		{
			error = null;
			server_phone_cars_callContextArgs server_phone_cars_callContextArgs2 = new server_phone_cars_callContextArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_cars_callContextArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_familyGpsArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_familyGpsArgs dto, out string error)
		{
			error = null;
			server_phone_cars_familyGpsArgs server_phone_cars_familyGpsArgs2 = new server_phone_cars_familyGpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_familyGpsArgs2.A0 = value;
			dto = server_phone_cars_familyGpsArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_favoritesMergeArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_favoritesMergeArgs dto, out string error)
		{
			error = null;
			server_phone_cars_favoritesMergeArgs server_phone_cars_favoritesMergeArgs2 = new server_phone_cars_favoritesMergeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_favoritesMergeArgs2.A0 = value;
			dto = server_phone_cars_favoritesMergeArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_favoriteToggleArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_favoriteToggleArgs dto, out string error)
		{
			error = null;
			server_phone_cars_favoriteToggleArgs server_phone_cars_favoriteToggleArgs2 = new server_phone_cars_favoriteToggleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_favoriteToggleArgs2.A0 = value;
			dto = server_phone_cars_favoriteToggleArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_getArrestedListArgs
	{
		public static bool TryParse(object[] wire, out server_phone_cars_getArrestedListArgs dto, out string error)
		{
			error = null;
			server_phone_cars_getArrestedListArgs server_phone_cars_getArrestedListArgs2 = new server_phone_cars_getArrestedListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_cars_getArrestedListArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_getArrestedTransferTargetsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_getArrestedTransferTargetsArgs dto, out string error)
		{
			error = null;
			server_phone_cars_getArrestedTransferTargetsArgs server_phone_cars_getArrestedTransferTargetsArgs2 = new server_phone_cars_getArrestedTransferTargetsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_getArrestedTransferTargetsArgs2.A0 = value;
			dto = server_phone_cars_getArrestedTransferTargetsArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_cars_loadArgs dto, out string error)
		{
			error = null;
			server_phone_cars_loadArgs server_phone_cars_loadArgs2 = new server_phone_cars_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_cars_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_spawnFamilyArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_spawnFamilyArgs dto, out string error)
		{
			error = null;
			server_phone_cars_spawnFamilyArgs server_phone_cars_spawnFamilyArgs2 = new server_phone_cars_spawnFamilyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_spawnFamilyArgs2.A0 = value;
			dto = server_phone_cars_spawnFamilyArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_transferArrestedArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_transferArrestedArgs dto, out string error)
		{
			error = null;
			server_phone_cars_transferArrestedArgs server_phone_cars_transferArrestedArgs2 = new server_phone_cars_transferArrestedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_transferArrestedArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_cars_transferArrestedArgs2.A1 = value2;
			dto = server_phone_cars_transferArrestedArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_transferArrestedAllArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_transferArrestedAllArgs dto, out string error)
		{
			error = null;
			server_phone_cars_transferArrestedAllArgs server_phone_cars_transferArrestedAllArgs2 = new server_phone_cars_transferArrestedAllArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_transferArrestedAllArgs2.A0 = value;
			dto = server_phone_cars_transferArrestedAllArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_transferHomeArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_transferHomeArgs dto, out string error)
		{
			error = null;
			server_phone_cars_transferHomeArgs server_phone_cars_transferHomeArgs2 = new server_phone_cars_transferHomeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_transferHomeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_cars_transferHomeArgs2.A1 = value2;
			dto = server_phone_cars_transferHomeArgs2;
			return true;
		}
	}

	public sealed class server_phone_cars_transferTargetsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_cars_transferTargetsArgs dto, out string error)
		{
			error = null;
			server_phone_cars_transferTargetsArgs server_phone_cars_transferTargetsArgs2 = new server_phone_cars_transferTargetsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_cars_transferTargetsArgs2.A0 = value;
			dto = server_phone_cars_transferTargetsArgs2;
			return true;
		}
	}

	public sealed class server_phone_closeArgs
	{
		public static bool TryParse(object[] wire, out server_phone_closeArgs dto, out string error)
		{
			error = null;
			server_phone_closeArgs server_phone_closeArgs2 = new server_phone_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_closeArgs2;
			return true;
		}
	}

	public sealed class server_phone_dellBlackListArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_dellBlackListArgs dto, out string error)
		{
			error = null;
			server_phone_dellBlackListArgs server_phone_dellBlackListArgs2 = new server_phone_dellBlackListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_dellBlackListArgs2.A0 = value;
			dto = server_phone_dellBlackListArgs2;
			return true;
		}
	}

	public sealed class server_phone_dellContactArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_dellContactArgs dto, out string error)
		{
			error = null;
			server_phone_dellContactArgs server_phone_dellContactArgs2 = new server_phone_dellContactArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_dellContactArgs2.A0 = value;
			dto = server_phone_dellContactArgs2;
			return true;
		}
	}

	public sealed class server_phone_dellGalleryArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_dellGalleryArgs dto, out string error)
		{
			error = null;
			server_phone_dellGalleryArgs server_phone_dellGalleryArgs2 = new server_phone_dellGalleryArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_dellGalleryArgs2.A0 = value;
			dto = server_phone_dellGalleryArgs2;
			return true;
		}
	}

	public sealed class server_phone_forbes_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_forbes_loadArgs dto, out string error)
		{
			error = null;
			server_phone_forbes_loadArgs server_phone_forbes_loadArgs2 = new server_phone_forbes_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_forbes_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_getChatStatusArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_getChatStatusArgs dto, out string error)
		{
			error = null;
			server_phone_getChatStatusArgs server_phone_getChatStatusArgs2 = new server_phone_getChatStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_getChatStatusArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_getChatStatusArgs2.A1 = value2;
			dto = server_phone_getChatStatusArgs2;
			return true;
		}
	}

	public sealed class server_phone_getMsgArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_getMsgArgs dto, out string error)
		{
			error = null;
			server_phone_getMsgArgs server_phone_getMsgArgs2 = new server_phone_getMsgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_getMsgArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_getMsgArgs2.A1 = value2;
			dto = server_phone_getMsgArgs2;
			return true;
		}
	}

	public sealed class server_phone_house_loadArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_house_loadArgs dto, out string error)
		{
			error = null;
			server_phone_house_loadArgs server_phone_house_loadArgs2 = new server_phone_house_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_house_loadArgs2.A0 = value;
			dto = server_phone_house_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_house_moneyOperationArgs
	{
		public string A0 { get; set; }

		public long A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_house_moneyOperationArgs dto, out string error)
		{
			error = null;
			server_phone_house_moneyOperationArgs server_phone_house_moneyOperationArgs2 = new server_phone_house_moneyOperationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_house_moneyOperationArgs2.A0 = value;
			if (!TryLong(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_house_moneyOperationArgs2.A1 = value2;
			dto = server_phone_house_moneyOperationArgs2;
			return true;
		}
	}

	public sealed class server_phone_loadNewsArgs
	{
		public static bool TryParse(object[] wire, out server_phone_loadNewsArgs dto, out string error)
		{
			error = null;
			server_phone_loadNewsArgs server_phone_loadNewsArgs2 = new server_phone_loadNewsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_loadNewsArgs2;
			return true;
		}
	}

	public sealed class server_phone_loadPropertyArgs
	{
		public static bool TryParse(object[] wire, out server_phone_loadPropertyArgs dto, out string error)
		{
			error = null;
			server_phone_loadPropertyArgs server_phone_loadPropertyArgs2 = new server_phone_loadPropertyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_loadPropertyArgs2;
			return true;
		}
	}

	public sealed class server_phone_mech_cancelArgs
	{
		public static bool TryParse(object[] wire, out server_phone_mech_cancelArgs dto, out string error)
		{
			error = null;
			server_phone_mech_cancelArgs server_phone_mech_cancelArgs2 = new server_phone_mech_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_mech_cancelArgs2;
			return true;
		}
	}

	public sealed class server_phone_mech_orderArgs
	{
		public static bool TryParse(object[] wire, out server_phone_mech_orderArgs dto, out string error)
		{
			error = null;
			server_phone_mech_orderArgs server_phone_mech_orderArgs2 = new server_phone_mech_orderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_mech_orderArgs2;
			return true;
		}
	}

	public sealed class server_phone_mechjob_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_mechjob_loadArgs dto, out string error)
		{
			error = null;
			server_phone_mechjob_loadArgs server_phone_mechjob_loadArgs2 = new server_phone_mechjob_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_mechjob_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_mechjob_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_mechjob_takeArgs dto, out string error)
		{
			error = null;
			server_phone_mechjob_takeArgs server_phone_mechjob_takeArgs2 = new server_phone_mechjob_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_mechjob_takeArgs2.A0 = value;
			dto = server_phone_mechjob_takeArgs2;
			return true;
		}
	}

	public sealed class server_phone_openArgs
	{
		public static bool TryParse(object[] wire, out server_phone_openArgs dto, out string error)
		{
			error = null;
			server_phone_openArgs server_phone_openArgs2 = new server_phone_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_openArgs2;
			return true;
		}
	}

	public sealed class server_phone_putArgs
	{
		public static bool TryParse(object[] wire, out server_phone_putArgs dto, out string error)
		{
			error = null;
			server_phone_putArgs server_phone_putArgs2 = new server_phone_putArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_putArgs2;
			return true;
		}
	}

	public sealed class server_phone_recentsClearArgs
	{
		public static bool TryParse(object[] wire, out server_phone_recentsClearArgs dto, out string error)
		{
			error = null;
			server_phone_recentsClearArgs server_phone_recentsClearArgs2 = new server_phone_recentsClearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_recentsClearArgs2;
			return true;
		}
	}

	public sealed class server_phone_sendMsgArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_sendMsgArgs dto, out string error)
		{
			error = null;
			server_phone_sendMsgArgs server_phone_sendMsgArgs2 = new server_phone_sendMsgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_sendMsgArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_sendMsgArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_sendMsgArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_phone_sendMsgArgs2.A3 = value4;
			dto = server_phone_sendMsgArgs2;
			return true;
		}
	}

	public sealed class server_phone_sendSystemMsgArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_sendSystemMsgArgs dto, out string error)
		{
			error = null;
			server_phone_sendSystemMsgArgs server_phone_sendSystemMsgArgs2 = new server_phone_sendSystemMsgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_sendSystemMsgArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_sendSystemMsgArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_sendSystemMsgArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_phone_sendSystemMsgArgs2.A3 = value4;
			dto = server_phone_sendSystemMsgArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_airArgs
	{
		public static bool TryParse(object[] wire, out server_phone_settings_airArgs dto, out string error)
		{
			error = null;
			server_phone_settings_airArgs server_phone_settings_airArgs2 = new server_phone_settings_airArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_settings_airArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_avatarArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_settings_avatarArgs dto, out string error)
		{
			error = null;
			server_phone_settings_avatarArgs server_phone_settings_avatarArgs2 = new server_phone_settings_avatarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_settings_avatarArgs2.A0 = value;
			dto = server_phone_settings_avatarArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_bellIdArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_settings_bellIdArgs dto, out string error)
		{
			error = null;
			server_phone_settings_bellIdArgs server_phone_settings_bellIdArgs2 = new server_phone_settings_bellIdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_settings_bellIdArgs2.A0 = value;
			dto = server_phone_settings_bellIdArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_forbesVisibleArgs
	{
		public static bool TryParse(object[] wire, out server_phone_settings_forbesVisibleArgs dto, out string error)
		{
			error = null;
			server_phone_settings_forbesVisibleArgs server_phone_settings_forbesVisibleArgs2 = new server_phone_settings_forbesVisibleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_settings_forbesVisibleArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_removeSimArgs
	{
		public static bool TryParse(object[] wire, out server_phone_settings_removeSimArgs dto, out string error)
		{
			error = null;
			server_phone_settings_removeSimArgs server_phone_settings_removeSimArgs2 = new server_phone_settings_removeSimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_settings_removeSimArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_smsIdArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_settings_smsIdArgs dto, out string error)
		{
			error = null;
			server_phone_settings_smsIdArgs server_phone_settings_smsIdArgs2 = new server_phone_settings_smsIdArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_settings_smsIdArgs2.A0 = value;
			dto = server_phone_settings_smsIdArgs2;
			return true;
		}
	}

	public sealed class server_phone_settings_wallpaperArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_settings_wallpaperArgs dto, out string error)
		{
			error = null;
			server_phone_settings_wallpaperArgs server_phone_settings_wallpaperArgs2 = new server_phone_settings_wallpaperArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_settings_wallpaperArgs2.A0 = value;
			dto = server_phone_settings_wallpaperArgs2;
			return true;
		}
	}

	public sealed class server_phone_sNumberArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_sNumberArgs dto, out string error)
		{
			error = null;
			server_phone_sNumberArgs server_phone_sNumberArgs2 = new server_phone_sNumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_sNumberArgs2.A0 = value;
			dto = server_phone_sNumberArgs2;
			return true;
		}
	}

	public sealed class server_phone_takeArgs
	{
		public static bool TryParse(object[] wire, out server_phone_takeArgs dto, out string error)
		{
			error = null;
			server_phone_takeArgs server_phone_takeArgs2 = new server_phone_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_takeArgs2;
			return true;
		}
	}

	public sealed class server_phone_taxi_cancelArgs
	{
		public static bool TryParse(object[] wire, out server_phone_taxi_cancelArgs dto, out string error)
		{
			error = null;
			server_phone_taxi_cancelArgs server_phone_taxi_cancelArgs2 = new server_phone_taxi_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_taxi_cancelArgs2;
			return true;
		}
	}

	public sealed class server_phone_taxi_orderArgs
	{
		public static bool TryParse(object[] wire, out server_phone_taxi_orderArgs dto, out string error)
		{
			error = null;
			server_phone_taxi_orderArgs server_phone_taxi_orderArgs2 = new server_phone_taxi_orderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_taxi_orderArgs2;
			return true;
		}
	}

	public sealed class server_phone_taxijob_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_taxijob_loadArgs dto, out string error)
		{
			error = null;
			server_phone_taxijob_loadArgs server_phone_taxijob_loadArgs2 = new server_phone_taxijob_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_taxijob_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_taxijob_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_taxijob_takeArgs dto, out string error)
		{
			error = null;
			server_phone_taxijob_takeArgs server_phone_taxijob_takeArgs2 = new server_phone_taxijob_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_taxijob_takeArgs2.A0 = value;
			dto = server_phone_taxijob_takeArgs2;
			return true;
		}
	}

	public sealed class server_phone_tinder_actionArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_tinder_actionArgs dto, out string error)
		{
			error = null;
			server_phone_tinder_actionArgs server_phone_tinder_actionArgs2 = new server_phone_tinder_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_tinder_actionArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_tinder_actionArgs2.A1 = value2;
			dto = server_phone_tinder_actionArgs2;
			return true;
		}
	}

	public sealed class server_phone_tinder_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_tinder_loadArgs dto, out string error)
		{
			error = null;
			server_phone_tinder_loadArgs server_phone_tinder_loadArgs2 = new server_phone_tinder_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_tinder_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_tinder_saveArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_tinder_saveArgs dto, out string error)
		{
			error = null;
			server_phone_tinder_saveArgs server_phone_tinder_saveArgs2 = new server_phone_tinder_saveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_tinder_saveArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_tinder_saveArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_tinder_saveArgs2.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_phone_tinder_saveArgs2.A3 = value4;
			dto = server_phone_tinder_saveArgs2;
			return true;
		}
	}

	public sealed class server_phone_truck_cancelArgs
	{
		public static bool TryParse(object[] wire, out server_phone_truck_cancelArgs dto, out string error)
		{
			error = null;
			server_phone_truck_cancelArgs server_phone_truck_cancelArgs2 = new server_phone_truck_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_truck_cancelArgs2;
			return true;
		}
	}

	public sealed class server_phone_truck_loadArgs
	{
		public static bool TryParse(object[] wire, out server_phone_truck_loadArgs dto, out string error)
		{
			error = null;
			server_phone_truck_loadArgs server_phone_truck_loadArgs2 = new server_phone_truck_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_phone_truck_loadArgs2;
			return true;
		}
	}

	public sealed class server_phone_truck_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_truck_takeArgs dto, out string error)
		{
			error = null;
			server_phone_truck_takeArgs server_phone_truck_takeArgs2 = new server_phone_truck_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_truck_takeArgs2.A0 = value;
			dto = server_phone_truck_takeArgs2;
			return true;
		}
	}

	public sealed class server_phone_updateContactArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_updateContactArgs dto, out string error)
		{
			error = null;
			server_phone_updateContactArgs server_phone_updateContactArgs2 = new server_phone_updateContactArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_updateContactArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_updateContactArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_phone_updateContactArgs2.A2 = value3;
			dto = server_phone_updateContactArgs2;
			return true;
		}
	}

	public sealed class server_phone_uploadPhotoArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_uploadPhotoArgs dto, out string error)
		{
			error = null;
			server_phone_uploadPhotoArgs server_phone_uploadPhotoArgs2 = new server_phone_uploadPhotoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_uploadPhotoArgs2.A0 = value;
			dto = server_phone_uploadPhotoArgs2;
			return true;
		}
	}

	public sealed class server_phone_writeArgs
	{
		public int A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_phone_writeArgs dto, out string error)
		{
			error = null;
			server_phone_writeArgs server_phone_writeArgs2 = new server_phone_writeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_phone_writeArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_phone_writeArgs2.A1 = value2;
			dto = server_phone_writeArgs2;
			return true;
		}
	}

	public sealed class server_pickup_boxArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_pickup_boxArgs dto, out string error)
		{
			error = null;
			server_pickup_boxArgs server_pickup_boxArgs2 = new server_pickup_boxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_pickup_boxArgs2.A0 = value;
			dto = server_pickup_boxArgs2;
			return true;
		}
	}

	public sealed class server_player_voidRescueArgs
	{
		public static bool TryParse(object[] wire, out server_player_voidRescueArgs dto, out string error)
		{
			error = null;
			server_player_voidRescueArgs server_player_voidRescueArgs2 = new server_player_voidRescueArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_player_voidRescueArgs2;
			return true;
		}
	}

	public sealed class server_playersOnline_fpsArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_playersOnline_fpsArgs dto, out string error)
		{
			error = null;
			server_playersOnline_fpsArgs server_playersOnline_fpsArgs2 = new server_playersOnline_fpsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_playersOnline_fpsArgs2.A0 = value;
			dto = server_playersOnline_fpsArgs2;
			return true;
		}
	}

	public sealed class server_playersOnline_viewArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out server_playersOnline_viewArgs dto, out string error)
		{
			error = null;
			server_playersOnline_viewArgs server_playersOnline_viewArgs2 = new server_playersOnline_viewArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_playersOnline_viewArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_playersOnline_viewArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_playersOnline_viewArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_playersOnline_viewArgs2.A3 = value4;
			dto = server_playersOnline_viewArgs2;
			return true;
		}
	}

	public sealed class server_policecomputer_getDataBaseListArgs
	{
		public static bool TryParse(object[] wire, out server_policecomputer_getDataBaseListArgs dto, out string error)
		{
			error = null;
			server_policecomputer_getDataBaseListArgs server_policecomputer_getDataBaseListArgs2 = new server_policecomputer_getDataBaseListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_policecomputer_getDataBaseListArgs2;
			return true;
		}
	}

	public sealed class server_policecomputer_getDataBasePlayerCardArgs
	{
		public static bool TryParse(object[] wire, out server_policecomputer_getDataBasePlayerCardArgs dto, out string error)
		{
			error = null;
			server_policecomputer_getDataBasePlayerCardArgs server_policecomputer_getDataBasePlayerCardArgs2 = new server_policecomputer_getDataBasePlayerCardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_policecomputer_getDataBasePlayerCardArgs2;
			return true;
		}
	}

	public sealed class server_quest_actionArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_actionArgs dto, out string error)
		{
			error = null;
			server_quest_actionArgs server_quest_actionArgs2 = new server_quest_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_actionArgs2.A0 = value;
			dto = server_quest_actionArgs2;
			return true;
		}
	}

	public sealed class server_quest_activeCancelArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_activeCancelArgs dto, out string error)
		{
			error = null;
			server_quest_activeCancelArgs server_quest_activeCancelArgs2 = new server_quest_activeCancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_activeCancelArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_quest_activeCancelArgs2.A1 = value2;
			dto = server_quest_activeCancelArgs2;
			return true;
		}
	}

	public sealed class server_quest_clearArgs
	{
		public static bool TryParse(object[] wire, out server_quest_clearArgs dto, out string error)
		{
			error = null;
			server_quest_clearArgs server_quest_clearArgs2 = new server_quest_clearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_quest_clearArgs2;
			return true;
		}
	}

	public sealed class server_quest_performArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_performArgs dto, out string error)
		{
			error = null;
			server_quest_performArgs server_quest_performArgs2 = new server_quest_performArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_performArgs2.A0 = value;
			dto = server_quest_performArgs2;
			return true;
		}
	}

	public sealed class server_quest_selectQuestArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_selectQuestArgs dto, out string error)
		{
			error = null;
			server_quest_selectQuestArgs server_quest_selectQuestArgs2 = new server_quest_selectQuestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_selectQuestArgs2.A0 = value;
			dto = server_quest_selectQuestArgs2;
			return true;
		}
	}

	public sealed class server_quest_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_takeArgs dto, out string error)
		{
			error = null;
			server_quest_takeArgs server_quest_takeArgs2 = new server_quest_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_takeArgs2.A0 = value;
			dto = server_quest_takeArgs2;
			return true;
		}
	}

	public sealed class server_quest_waypointArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_quest_waypointArgs dto, out string error)
		{
			error = null;
			server_quest_waypointArgs server_quest_waypointArgs2 = new server_quest_waypointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_quest_waypointArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_quest_waypointArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_quest_waypointArgs2.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_quest_waypointArgs2.A3 = value4;
			dto = server_quest_waypointArgs2;
			return true;
		}
	}

	public sealed class server_raiseArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_raiseArgs dto, out string error)
		{
			error = null;
			server_raiseArgs server_raiseArgs2 = new server_raiseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_raiseArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_raiseArgs2;
			return true;
		}
	}

	public sealed class server_rating_getTopArgs
	{
		public static bool TryParse(object[] wire, out server_rating_getTopArgs dto, out string error)
		{
			error = null;
			server_rating_getTopArgs server_rating_getTopArgs2 = new server_rating_getTopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_rating_getTopArgs2;
			return true;
		}
	}

	public sealed class server_remove_boxArgs
	{
		public float A0 { get; set; }

		public static bool TryParse(object[] wire, out server_remove_boxArgs dto, out string error)
		{
			error = null;
			server_remove_boxArgs server_remove_boxArgs2 = new server_remove_boxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_remove_boxArgs2.A0 = value;
			dto = server_remove_boxArgs2;
			return true;
		}
	}

	public sealed class server_rentcar_buyArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public static bool TryParse(object[] wire, out server_rentcar_buyArgs dto, out string error)
		{
			error = null;
			server_rentcar_buyArgs server_rentcar_buyArgs2 = new server_rentcar_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_rentcar_buyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_rentcar_buyArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			server_rentcar_buyArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			server_rentcar_buyArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			dto = server_rentcar_buyArgs2;
			return true;
		}
	}

	public sealed class server_rentcar_funcArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_rentcar_funcArgs dto, out string error)
		{
			error = null;
			server_rentcar_funcArgs server_rentcar_funcArgs2 = new server_rentcar_funcArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rentcar_funcArgs2.A0 = value;
			dto = server_rentcar_funcArgs2;
			return true;
		}
	}

	public sealed class server_rieltagency_buyArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_rieltagency_buyArgs dto, out string error)
		{
			error = null;
			server_rieltagency_buyArgs server_rieltagency_buyArgs2 = new server_rieltagency_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rieltagency_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_rieltagency_buyArgs2.A1 = value2;
			dto = server_rieltagency_buyArgs2;
			return true;
		}
	}

	public sealed class server_rieltagency_closeArgs
	{
		public static bool TryParse(object[] wire, out server_rieltagency_closeArgs dto, out string error)
		{
			error = null;
			server_rieltagency_closeArgs server_rieltagency_closeArgs2 = new server_rieltagency_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_rieltagency_closeArgs2;
			return true;
		}
	}

	public sealed class server_rl_day_loadArgs
	{
		public static bool TryParse(object[] wire, out server_rl_day_loadArgs dto, out string error)
		{
			error = null;
			server_rl_day_loadArgs server_rl_day_loadArgs2 = new server_rl_day_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_rl_day_loadArgs2;
			return true;
		}
	}

	public sealed class server_rl_day_takeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_rl_day_takeArgs dto, out string error)
		{
			error = null;
			server_rl_day_takeArgs server_rl_day_takeArgs2 = new server_rl_day_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rl_day_takeArgs2.A0 = value;
			dto = server_rl_day_takeArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_buyArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_rl_month_buyArgs dto, out string error)
		{
			error = null;
			server_rl_month_buyArgs server_rl_month_buyArgs2 = new server_rl_month_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rl_month_buyArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_rl_month_buyArgs2.A1 = value2;
			dto = server_rl_month_buyArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_claimArgs
	{
		public static bool TryParse(object[] wire, out server_rl_month_claimArgs dto, out string error)
		{
			error = null;
			server_rl_month_claimArgs server_rl_month_claimArgs2 = new server_rl_month_claimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_rl_month_claimArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_dailyTakeArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_rl_month_dailyTakeArgs dto, out string error)
		{
			error = null;
			server_rl_month_dailyTakeArgs server_rl_month_dailyTakeArgs2 = new server_rl_month_dailyTakeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rl_month_dailyTakeArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_rl_month_dailyTakeArgs2.A1 = value2;
			dto = server_rl_month_dailyTakeArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_loadArgs
	{
		public static bool TryParse(object[] wire, out server_rl_month_loadArgs dto, out string error)
		{
			error = null;
			server_rl_month_loadArgs server_rl_month_loadArgs2 = new server_rl_month_loadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_rl_month_loadArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_selectArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_rl_month_selectArgs dto, out string error)
		{
			error = null;
			server_rl_month_selectArgs server_rl_month_selectArgs2 = new server_rl_month_selectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rl_month_selectArgs2.A0 = value;
			dto = server_rl_month_selectArgs2;
			return true;
		}
	}

	public sealed class server_rl_month_takeArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_rl_month_takeArgs dto, out string error)
		{
			error = null;
			server_rl_month_takeArgs server_rl_month_takeArgs2 = new server_rl_month_takeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_rl_month_takeArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_rl_month_takeArgs2.A1 = value2;
			dto = server_rl_month_takeArgs2;
			return true;
		}
	}

	public sealed class server_roulette_buyArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out server_roulette_buyArgs dto, out string error)
		{
			error = null;
			server_roulette_buyArgs server_roulette_buyArgs2 = new server_roulette_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_roulette_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_roulette_buyArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_roulette_buyArgs2.A2 = value3;
			dto = server_roulette_buyArgs2;
			return true;
		}
	}

	public sealed class server_roulette_CHARACTER_LEAVE_PLACEArgs
	{
		public static bool TryParse(object[] wire, out server_roulette_CHARACTER_LEAVE_PLACEArgs dto, out string error)
		{
			error = null;
			server_roulette_CHARACTER_LEAVE_PLACEArgs server_roulette_CHARACTER_LEAVE_PLACEArgs2 = new server_roulette_CHARACTER_LEAVE_PLACEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_roulette_CHARACTER_LEAVE_PLACEArgs2;
			return true;
		}
	}

	public sealed class server_roulette_CHARACTER_OCCUPY_PLACEArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_roulette_CHARACTER_OCCUPY_PLACEArgs dto, out string error)
		{
			error = null;
			server_roulette_CHARACTER_OCCUPY_PLACEArgs server_roulette_CHARACTER_OCCUPY_PLACEArgs2 = new server_roulette_CHARACTER_OCCUPY_PLACEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_roulette_CHARACTER_OCCUPY_PLACEArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_roulette_CHARACTER_OCCUPY_PLACEArgs2.A1 = value2;
			dto = server_roulette_CHARACTER_OCCUPY_PLACEArgs2;
			return true;
		}
	}

	public sealed class server_roulette_CLEAR_TABLEArgs
	{
		public static bool TryParse(object[] wire, out server_roulette_CLEAR_TABLEArgs dto, out string error)
		{
			error = null;
			server_roulette_CLEAR_TABLEArgs server_roulette_CLEAR_TABLEArgs2 = new server_roulette_CLEAR_TABLEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_roulette_CLEAR_TABLEArgs2;
			return true;
		}
	}

	public sealed class server_roulette_confirmArgs
	{
		public bool A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_roulette_confirmArgs dto, out string error)
		{
			error = null;
			server_roulette_confirmArgs server_roulette_confirmArgs2 = new server_roulette_confirmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_roulette_confirmArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_roulette_confirmArgs2.A1 = value2;
			dto = server_roulette_confirmArgs2;
			return true;
		}
	}

	public sealed class server_roulette_CREATE_BETArgs
	{
		public long A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public static bool TryParse(object[] wire, out server_roulette_CREATE_BETArgs dto, out string error)
		{
			error = null;
			server_roulette_CREATE_BETArgs server_roulette_CREATE_BETArgs2 = new server_roulette_CREATE_BETArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryLong(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_roulette_CREATE_BETArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_roulette_CREATE_BETArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_roulette_CREATE_BETArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_roulette_CREATE_BETArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_roulette_CREATE_BETArgs2.A4 = value5;
			dto = server_roulette_CREATE_BETArgs2;
			return true;
		}
	}

	public sealed class server_roulette_DESTROY_LAST_BETArgs
	{
		public static bool TryParse(object[] wire, out server_roulette_DESTROY_LAST_BETArgs dto, out string error)
		{
			error = null;
			server_roulette_DESTROY_LAST_BETArgs server_roulette_DESTROY_LAST_BETArgs2 = new server_roulette_DESTROY_LAST_BETArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_roulette_DESTROY_LAST_BETArgs2;
			return true;
		}
	}

	public sealed class server_roulette_openArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_roulette_openArgs dto, out string error)
		{
			error = null;
			server_roulette_openArgs server_roulette_openArgs2 = new server_roulette_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_roulette_openArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_roulette_openArgs2.A1 = value2;
			dto = server_roulette_openArgs2;
			return true;
		}
	}

	public sealed class server_sapper_betArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_sapper_betArgs dto, out string error)
		{
			error = null;
			server_sapper_betArgs server_sapper_betArgs2 = new server_sapper_betArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sapper_betArgs2.A0 = value;
			dto = server_sapper_betArgs2;
			return true;
		}
	}

	public sealed class server_sapper_endArgs
	{
		public static bool TryParse(object[] wire, out server_sapper_endArgs dto, out string error)
		{
			error = null;
			server_sapper_endArgs server_sapper_endArgs2 = new server_sapper_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_sapper_endArgs2;
			return true;
		}
	}

	public sealed class server_sapper_moveArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sapper_moveArgs dto, out string error)
		{
			error = null;
			server_sapper_moveArgs server_sapper_moveArgs2 = new server_sapper_moveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sapper_moveArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_sapper_moveArgs2.A1 = value2;
			dto = server_sapper_moveArgs2;
			return true;
		}
	}

	public sealed class server_session_updateArgs
	{
		public static bool TryParse(object[] wire, out server_session_updateArgs dto, out string error)
		{
			error = null;
			server_session_updateArgs server_session_updateArgs2 = new server_session_updateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_session_updateArgs2;
			return true;
		}
	}

	public sealed class server_sessionWire_ackArgs
	{
		public static bool TryParse(object[] wire, out server_sessionWire_ackArgs dto, out string error)
		{
			error = null;
			server_sessionWire_ackArgs server_sessionWire_ackArgs2 = new server_sessionWire_ackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_sessionWire_ackArgs2;
			return true;
		}
	}

	public sealed class Server_setComponentVariationArgs
	{
		public static bool TryParse(object[] wire, out Server_setComponentVariationArgs dto, out string error)
		{
			error = null;
			Server_setComponentVariationArgs server_setComponentVariationArgs = new Server_setComponentVariationArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_setComponentVariationArgs;
			return true;
		}
	}

	public sealed class Server_setComponentVariationForeachArgs
	{
		public static bool TryParse(object[] wire, out Server_setComponentVariationForeachArgs dto, out string error)
		{
			error = null;
			Server_setComponentVariationForeachArgs server_setComponentVariationForeachArgs = new Server_setComponentVariationForeachArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_setComponentVariationForeachArgs;
			return true;
		}
	}

	public sealed class Server_setPlayerPropIndexArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out Server_setPlayerPropIndexArgs dto, out string error)
		{
			error = null;
			Server_setPlayerPropIndexArgs server_setPlayerPropIndexArgs = new Server_setPlayerPropIndexArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_setPlayerPropIndexArgs.A0 = value;
			dto = server_setPlayerPropIndexArgs;
			return true;
		}
	}

	public sealed class Server_setPlayerPropIndexForeachArgs
	{
		public static bool TryParse(object[] wire, out Server_setPlayerPropIndexForeachArgs dto, out string error)
		{
			error = null;
			Server_setPlayerPropIndexForeachArgs server_setPlayerPropIndexForeachArgs = new Server_setPlayerPropIndexForeachArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_setPlayerPropIndexForeachArgs;
			return true;
		}
	}

	public sealed class server_shop_closeArgs
	{
		public static bool TryParse(object[] wire, out server_shop_closeArgs dto, out string error)
		{
			error = null;
			server_shop_closeArgs server_shop_closeArgs2 = new server_shop_closeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_shop_closeArgs2;
			return true;
		}
	}

	public sealed class server_shop_favoritesGetArgs
	{
		public static bool TryParse(object[] wire, out server_shop_favoritesGetArgs dto, out string error)
		{
			error = null;
			server_shop_favoritesGetArgs server_shop_favoritesGetArgs2 = new server_shop_favoritesGetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_shop_favoritesGetArgs2;
			return true;
		}
	}

	public sealed class server_shop_favoritesToggleArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_shop_favoritesToggleArgs dto, out string error)
		{
			error = null;
			server_shop_favoritesToggleArgs server_shop_favoritesToggleArgs2 = new server_shop_favoritesToggleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_shop_favoritesToggleArgs2.A0 = value;
			dto = server_shop_favoritesToggleArgs2;
			return true;
		}
	}

	public sealed class server_sm_blackArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_blackArgs dto, out string error)
		{
			error = null;
			server_sm_blackArgs server_sm_blackArgs2 = new server_sm_blackArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_sm_blackArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_sm_blackArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = server_sm_blackArgs2;
			return true;
		}
	}

	public sealed class server_sm_crimeMissionArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_crimeMissionArgs dto, out string error)
		{
			error = null;
			server_sm_crimeMissionArgs server_sm_crimeMissionArgs2 = new server_sm_crimeMissionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sm_crimeMissionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_sm_crimeMissionArgs2.A1 = value2;
			dto = server_sm_crimeMissionArgs2;
			return true;
		}
	}

	public sealed class server_sm_fishingShopArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_fishingShopArgs dto, out string error)
		{
			error = null;
			server_sm_fishingShopArgs server_sm_fishingShopArgs2 = new server_sm_fishingShopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sm_fishingShopArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_sm_fishingShopArgs2.A1 = value2;
			dto = server_sm_fishingShopArgs2;
			return true;
		}
	}

	public sealed class server_sm_fractionArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_fractionArgs dto, out string error)
		{
			error = null;
			server_sm_fractionArgs server_sm_fractionArgs2 = new server_sm_fractionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sm_fractionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_sm_fractionArgs2.A1 = value2;
			dto = server_sm_fractionArgs2;
			return true;
		}
	}

	public sealed class server_sm_saluteShopArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_saluteShopArgs dto, out string error)
		{
			error = null;
			server_sm_saluteShopArgs server_sm_saluteShopArgs2 = new server_sm_saluteShopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_sm_saluteShopArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_sm_saluteShopArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = server_sm_saluteShopArgs2;
			return true;
		}
	}

	public sealed class server_sm_shopArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_sm_shopArgs dto, out string error)
		{
			error = null;
			server_sm_shopArgs server_sm_shopArgs2 = new server_sm_shopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_sm_shopArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_sm_shopArgs2.A1 = value2;
			dto = server_sm_shopArgs2;
			return true;
		}
	}

	public sealed class server_soundManager_requestArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_soundManager_requestArgs dto, out string error)
		{
			error = null;
			server_soundManager_requestArgs server_soundManager_requestArgs2 = new server_soundManager_requestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_soundManager_requestArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_soundManager_requestArgs2;
			return true;
		}
	}

	public sealed class server_soundManager_streamOutArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_soundManager_streamOutArgs dto, out string error)
		{
			error = null;
			server_soundManager_streamOutArgs server_soundManager_streamOutArgs2 = new server_soundManager_streamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_soundManager_streamOutArgs2.A0 = value;
			dto = server_soundManager_streamOutArgs2;
			return true;
		}
	}

	public sealed class server_soundManager_tryStopArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_soundManager_tryStopArgs dto, out string error)
		{
			error = null;
			server_soundManager_tryStopArgs server_soundManager_tryStopArgs2 = new server_soundManager_tryStopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_soundManager_tryStopArgs2.A0 = value;
			dto = server_soundManager_tryStopArgs2;
			return true;
		}
	}

	public sealed class server_spawn_clientReadyArgs
	{
		public static bool TryParse(object[] wire, out server_spawn_clientReadyArgs dto, out string error)
		{
			error = null;
			server_spawn_clientReadyArgs server_spawn_clientReadyArgs2 = new server_spawn_clientReadyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_spawn_clientReadyArgs2;
			return true;
		}
	}

	public sealed class server_spawn_parking_carArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_spawn_parking_carArgs dto, out string error)
		{
			error = null;
			server_spawn_parking_carArgs server_spawn_parking_carArgs2 = new server_spawn_parking_carArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_spawn_parking_carArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_spawn_parking_carArgs2.A1 = value2;
			dto = server_spawn_parking_carArgs2;
			return true;
		}
	}

	public sealed class server_spin_betArgs
	{
		public long A0 { get; set; }

		public static bool TryParse(object[] wire, out server_spin_betArgs dto, out string error)
		{
			error = null;
			server_spin_betArgs server_spin_betArgs2 = new server_spin_betArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryLong(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_spin_betArgs2.A0 = value;
			dto = server_spin_betArgs2;
			return true;
		}
	}

	public sealed class server_spin_LEAVE_SLOTArgs
	{
		public static bool TryParse(object[] wire, out server_spin_LEAVE_SLOTArgs dto, out string error)
		{
			error = null;
			server_spin_LEAVE_SLOTArgs server_spin_LEAVE_SLOTArgs2 = new server_spin_LEAVE_SLOTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_spin_LEAVE_SLOTArgs2;
			return true;
		}
	}

	public sealed class server_spin_OCCUPY_SLOTArgs
	{
		public int A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public float A4 { get; set; }

		public static bool TryParse(object[] wire, out server_spin_OCCUPY_SLOTArgs dto, out string error)
		{
			error = null;
			server_spin_OCCUPY_SLOTArgs server_spin_OCCUPY_SLOTArgs2 = new server_spin_OCCUPY_SLOTArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 5)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_spin_OCCUPY_SLOTArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_spin_OCCUPY_SLOTArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_spin_OCCUPY_SLOTArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_spin_OCCUPY_SLOTArgs2.A3 = value4;
			if (!TryFloat(wire, 4, out var value5))
			{
				error = "a4";
				dto = null;
				return false;
			}
			server_spin_OCCUPY_SLOTArgs2.A4 = value5;
			dto = server_spin_OCCUPY_SLOTArgs2;
			return true;
		}
	}

	public sealed class server_startGameArgs
	{
		public static bool TryParse(object[] wire, out server_startGameArgs dto, out string error)
		{
			error = null;
			server_startGameArgs server_startGameArgs2 = new server_startGameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_startGameArgs2;
			return true;
		}
	}

	public sealed class server_stationaryShield_hitArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_stationaryShield_hitArgs dto, out string error)
		{
			error = null;
			server_stationaryShield_hitArgs server_stationaryShield_hitArgs2 = new server_stationaryShield_hitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stationaryShield_hitArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_stationaryShield_hitArgs2.A1 = value2;
			dto = server_stationaryShield_hitArgs2;
			return true;
		}
	}

	public sealed class server_stationaryShield_vehicleImpactArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public float A2 { get; set; }

		public float A3 { get; set; }

		public static bool TryParse(object[] wire, out server_stationaryShield_vehicleImpactArgs dto, out string error)
		{
			error = null;
			server_stationaryShield_vehicleImpactArgs server_stationaryShield_vehicleImpactArgs2 = new server_stationaryShield_vehicleImpactArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stationaryShield_vehicleImpactArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_stationaryShield_vehicleImpactArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_stationaryShield_vehicleImpactArgs2.A2 = value3;
			if (!TryFloat(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_stationaryShield_vehicleImpactArgs2.A3 = value4;
			dto = server_stationaryShield_vehicleImpactArgs2;
			return true;
		}
	}

	public sealed class server_stream_acceptCallerArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_stream_acceptCallerArgs dto, out string error)
		{
			error = null;
			server_stream_acceptCallerArgs server_stream_acceptCallerArgs2 = new server_stream_acceptCallerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stream_acceptCallerArgs2.A0 = value;
			dto = server_stream_acceptCallerArgs2;
			return true;
		}
	}

	public sealed class server_stream_addToCallersArgs
	{
		public static bool TryParse(object[] wire, out server_stream_addToCallersArgs dto, out string error)
		{
			error = null;
			server_stream_addToCallersArgs server_stream_addToCallersArgs2 = new server_stream_addToCallersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_stream_addToCallersArgs2;
			return true;
		}
	}

	public sealed class server_stream_disableCallerArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_stream_disableCallerArgs dto, out string error)
		{
			error = null;
			server_stream_disableCallerArgs server_stream_disableCallerArgs2 = new server_stream_disableCallerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stream_disableCallerArgs2.A0 = value;
			dto = server_stream_disableCallerArgs2;
			return true;
		}
	}

	public sealed class server_stream_removeFromCallersArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_stream_removeFromCallersArgs dto, out string error)
		{
			error = null;
			server_stream_removeFromCallersArgs server_stream_removeFromCallersArgs2 = new server_stream_removeFromCallersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stream_removeFromCallersArgs2.A0 = value;
			dto = server_stream_removeFromCallersArgs2;
			return true;
		}
	}

	public sealed class server_stream_sendMessageArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_stream_sendMessageArgs dto, out string error)
		{
			error = null;
			server_stream_sendMessageArgs server_stream_sendMessageArgs2 = new server_stream_sendMessageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_stream_sendMessageArgs2.A0 = value;
			dto = server_stream_sendMessageArgs2;
			return true;
		}
	}

	public sealed class server_streetrace_finishedArgs
	{
		public static bool TryParse(object[] wire, out server_streetrace_finishedArgs dto, out string error)
		{
			error = null;
			server_streetrace_finishedArgs server_streetrace_finishedArgs2 = new server_streetrace_finishedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_streetrace_finishedArgs2;
			return true;
		}
	}

	public sealed class server_streetrace_openArgs
	{
		public static bool TryParse(object[] wire, out server_streetrace_openArgs dto, out string error)
		{
			error = null;
			server_streetrace_openArgs server_streetrace_openArgs2 = new server_streetrace_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_streetrace_openArgs2;
			return true;
		}
	}

	public sealed class server_streetrace_positionArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out server_streetrace_positionArgs dto, out string error)
		{
			error = null;
			server_streetrace_positionArgs server_streetrace_positionArgs2 = new server_streetrace_positionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_streetrace_positionArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_streetrace_positionArgs2.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_streetrace_positionArgs2.A2 = value3;
			dto = server_streetrace_positionArgs2;
			return true;
		}
	}

	public sealed class server_supplyCombat_hitArgs
	{
		public object A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_supplyCombat_hitArgs dto, out string error)
		{
			error = null;
			server_supplyCombat_hitArgs server_supplyCombat_hitArgs2 = new server_supplyCombat_hitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_supplyCombat_hitArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryBool(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_supplyCombat_hitArgs2.A1 = value;
			dto = server_supplyCombat_hitArgs2;
			return true;
		}
	}

	public sealed class server_supplyUnloadArgs
	{
		public static bool TryParse(object[] wire, out server_supplyUnloadArgs dto, out string error)
		{
			error = null;
			server_supplyUnloadArgs server_supplyUnloadArgs2 = new server_supplyUnloadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_supplyUnloadArgs2;
			return true;
		}
	}

	public sealed class server_table_dronArgs
	{
		public static bool TryParse(object[] wire, out server_table_dronArgs dto, out string error)
		{
			error = null;
			server_table_dronArgs server_table_dronArgs2 = new server_table_dronArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_table_dronArgs2;
			return true;
		}
	}

	public sealed class server_table_editClothingSetArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_table_editClothingSetArgs dto, out string error)
		{
			error = null;
			server_table_editClothingSetArgs server_table_editClothingSetArgs2 = new server_table_editClothingSetArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_table_editClothingSetArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_table_editClothingSetArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_table_editClothingSetArgs2.A2 = value3;
			dto = server_table_editClothingSetArgs2;
			return true;
		}
	}

	public sealed class server_take_box_postavkaArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_take_box_postavkaArgs dto, out string error)
		{
			error = null;
			server_take_box_postavkaArgs server_take_box_postavkaArgs2 = new server_take_box_postavkaArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_take_box_postavkaArgs2.A0 = value;
			dto = server_take_box_postavkaArgs2;
			return true;
		}
	}

	public sealed class server_takeFractionAmmoArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_takeFractionAmmoArgs dto, out string error)
		{
			error = null;
			server_takeFractionAmmoArgs server_takeFractionAmmoArgs2 = new server_takeFractionAmmoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_takeFractionAmmoArgs2.A0 = value;
			dto = server_takeFractionAmmoArgs2;
			return true;
		}
	}

	public sealed class server_tattoo_buyArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public bool A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out server_tattoo_buyArgs dto, out string error)
		{
			error = null;
			server_tattoo_buyArgs server_tattoo_buyArgs2 = new server_tattoo_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_tattoo_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_tattoo_buyArgs2.A1 = value2;
			if (!TryBool(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_tattoo_buyArgs2.A2 = value3;
			server_tattoo_buyArgs2.A3 = ((wire.Length > 3 && wire[3] != null) ? wire[3].ToString() : null);
			dto = server_tattoo_buyArgs2;
			return true;
		}
	}

	public sealed class server_tattoo_removeArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_tattoo_removeArgs dto, out string error)
		{
			error = null;
			server_tattoo_removeArgs server_tattoo_removeArgs2 = new server_tattoo_removeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_tattoo_removeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_tattoo_removeArgs2.A1 = value2;
			server_tattoo_removeArgs2.A2 = ((wire.Length > 2 && wire[2] != null) ? wire[2].ToString() : null);
			dto = server_tattoo_removeArgs2;
			return true;
		}
	}

	public sealed class server_tattoo_removeZoneArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out server_tattoo_removeZoneArgs dto, out string error)
		{
			error = null;
			server_tattoo_removeZoneArgs server_tattoo_removeZoneArgs2 = new server_tattoo_removeZoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_tattoo_removeZoneArgs2.A0 = value;
			server_tattoo_removeZoneArgs2.A1 = ((wire.Length > 1 && wire[1] != null) ? wire[1].ToString() : null);
			dto = server_tattoo_removeZoneArgs2;
			return true;
		}
	}

	public sealed class server_tclNpcUseArgs
	{
		public static bool TryParse(object[] wire, out server_tclNpcUseArgs dto, out string error)
		{
			error = null;
			server_tclNpcUseArgs server_tclNpcUseArgs2 = new server_tclNpcUseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_tclNpcUseArgs2;
			return true;
		}
	}

	public sealed class server_telemetry_sessionArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_telemetry_sessionArgs dto, out string error)
		{
			error = null;
			server_telemetry_sessionArgs server_telemetry_sessionArgs2 = new server_telemetry_sessionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_telemetry_sessionArgs2.A0 = value;
			dto = server_telemetry_sessionArgs2;
			return true;
		}
	}

	public sealed class server_ticket_endArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_ticket_endArgs dto, out string error)
		{
			error = null;
			server_ticket_endArgs server_ticket_endArgs2 = new server_ticket_endArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_ticket_endArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_ticket_endArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_ticket_endArgs2.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_ticket_endArgs2.A3 = value4;
			dto = server_ticket_endArgs2;
			return true;
		}
	}

	public sealed class server_ticket_paymentArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_ticket_paymentArgs dto, out string error)
		{
			error = null;
			server_ticket_paymentArgs server_ticket_paymentArgs2 = new server_ticket_paymentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_ticket_paymentArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_ticket_paymentArgs2;
			return true;
		}
	}

	public sealed class server_updateAfkStatusArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out server_updateAfkStatusArgs dto, out string error)
		{
			error = null;
			server_updateAfkStatusArgs server_updateAfkStatusArgs2 = new server_updateAfkStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_updateAfkStatusArgs2.A0 = value;
			dto = server_updateAfkStatusArgs2;
			return true;
		}
	}

	public sealed class server_useCityhallLiftArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_useCityhallLiftArgs dto, out string error)
		{
			error = null;
			server_useCityhallLiftArgs server_useCityhallLiftArgs2 = new server_useCityhallLiftArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_useCityhallLiftArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_useCityhallLiftArgs2.A1 = value2;
			dto = server_useCityhallLiftArgs2;
			return true;
		}
	}

	public sealed class server_useEventArgs
	{
		public static bool TryParse(object[] wire, out server_useEventArgs dto, out string error)
		{
			error = null;
			server_useEventArgs e = new server_useEventArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = e;
			return true;
		}
	}

	public sealed class server_useNewsLiftArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_useNewsLiftArgs dto, out string error)
		{
			error = null;
			server_useNewsLiftArgs server_useNewsLiftArgs2 = new server_useNewsLiftArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_useNewsLiftArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_useNewsLiftArgs2.A1 = value2;
			dto = server_useNewsLiftArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_actionArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_actionArgs dto, out string error)
		{
			error = null;
			server_vehicle_actionArgs server_vehicle_actionArgs2 = new server_vehicle_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_vehicle_actionArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			server_vehicle_actionArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = server_vehicle_actionArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_detachPlayerArgs
	{
		public static bool TryParse(object[] wire, out server_vehicle_detachPlayerArgs dto, out string error)
		{
			error = null;
			server_vehicle_detachPlayerArgs server_vehicle_detachPlayerArgs2 = new server_vehicle_detachPlayerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_vehicle_detachPlayerArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_load_boxArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_load_boxArgs dto, out string error)
		{
			error = null;
			server_vehicle_load_boxArgs server_vehicle_load_boxArgs2 = new server_vehicle_load_boxArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_vehicle_load_boxArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_vehicle_load_boxArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_load_resourcesArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_load_resourcesArgs dto, out string error)
		{
			error = null;
			server_vehicle_load_resourcesArgs server_vehicle_load_resourcesArgs2 = new server_vehicle_load_resourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_vehicle_load_resourcesArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_vehicle_load_resourcesArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_tuningArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_tuningArgs dto, out string error)
		{
			error = null;
			server_vehicle_tuningArgs server_vehicle_tuningArgs2 = new server_vehicle_tuningArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_vehicle_tuningArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_vehicle_tuningArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_unload_resourcesArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_unload_resourcesArgs dto, out string error)
		{
			error = null;
			server_vehicle_unload_resourcesArgs server_vehicle_unload_resourcesArgs2 = new server_vehicle_unload_resourcesArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			server_vehicle_unload_resourcesArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = server_vehicle_unload_resourcesArgs2;
			return true;
		}
	}

	public sealed class server_vehicle_updateMileageArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicle_updateMileageArgs dto, out string error)
		{
			error = null;
			server_vehicle_updateMileageArgs server_vehicle_updateMileageArgs2 = new server_vehicle_updateMileageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicle_updateMileageArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_vehicle_updateMileageArgs2.A1 = value2;
			dto = server_vehicle_updateMileageArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_favorite_toggleArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicleRadio_favorite_toggleArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_favorite_toggleArgs server_vehicleRadio_favorite_toggleArgs2 = new server_vehicleRadio_favorite_toggleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicleRadio_favorite_toggleArgs2.A0 = value;
			dto = server_vehicleRadio_favorite_toggleArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_openArgs
	{
		public static bool TryParse(object[] wire, out server_vehicleRadio_openArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_openArgs server_vehicleRadio_openArgs2 = new server_vehicleRadio_openArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_vehicleRadio_openArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_playOrPauseArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public int A2 { get; set; }

		public bool A3 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicleRadio_playOrPauseArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_playOrPauseArgs server_vehicleRadio_playOrPauseArgs2 = new server_vehicleRadio_playOrPauseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicleRadio_playOrPauseArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_vehicleRadio_playOrPauseArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_vehicleRadio_playOrPauseArgs2.A2 = value3;
			if (!TryBool(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			server_vehicleRadio_playOrPauseArgs2.A3 = value4;
			dto = server_vehicleRadio_playOrPauseArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_setLoopedArgs
	{
		public string A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicleRadio_setLoopedArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_setLoopedArgs server_vehicleRadio_setLoopedArgs2 = new server_vehicleRadio_setLoopedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicleRadio_setLoopedArgs2.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_vehicleRadio_setLoopedArgs2.A1 = value2;
			dto = server_vehicleRadio_setLoopedArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_trackEndedArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicleRadio_trackEndedArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_trackEndedArgs server_vehicleRadio_trackEndedArgs2 = new server_vehicleRadio_trackEndedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicleRadio_trackEndedArgs2.A0 = value;
			dto = server_vehicleRadio_trackEndedArgs2;
			return true;
		}
	}

	public sealed class server_vehicleRadio_volume_changeArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_vehicleRadio_volume_changeArgs dto, out string error)
		{
			error = null;
			server_vehicleRadio_volume_changeArgs server_vehicleRadio_volume_changeArgs2 = new server_vehicleRadio_volume_changeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_vehicleRadio_volume_changeArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_vehicleRadio_volume_changeArgs2.A1 = value2;
			dto = server_vehicleRadio_volume_changeArgs2;
			return true;
		}
	}

	public sealed class server_warehouse_extractArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_warehouse_extractArgs dto, out string error)
		{
			error = null;
			server_warehouse_extractArgs server_warehouse_extractArgs2 = new server_warehouse_extractArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_warehouse_extractArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_warehouse_extractArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_warehouse_extractArgs2.A2 = value3;
			dto = server_warehouse_extractArgs2;
			return true;
		}
	}

	public sealed class server_warehouse_summaryRequestArgs
	{
		public static bool TryParse(object[] wire, out server_warehouse_summaryRequestArgs dto, out string error)
		{
			error = null;
			server_warehouse_summaryRequestArgs server_warehouse_summaryRequestArgs2 = new server_warehouse_summaryRequestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_warehouse_summaryRequestArgs2;
			return true;
		}
	}

	public sealed class server_weapon_ammoinArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_weapon_ammoinArgs dto, out string error)
		{
			error = null;
			server_weapon_ammoinArgs server_weapon_ammoinArgs2 = new server_weapon_ammoinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weapon_ammoinArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weapon_ammoinArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_weapon_ammoinArgs2.A2 = value3;
			dto = server_weapon_ammoinArgs2;
			return true;
		}
	}

	public sealed class server_weapon_reloadArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out server_weapon_reloadArgs dto, out string error)
		{
			error = null;
			server_weapon_reloadArgs server_weapon_reloadArgs2 = new server_weapon_reloadArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weapon_reloadArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weapon_reloadArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_weapon_reloadArgs2.A2 = value3;
			dto = server_weapon_reloadArgs2;
			return true;
		}
	}

	public sealed class server_weapon_removeArgs
	{
		public static bool TryParse(object[] wire, out server_weapon_removeArgs dto, out string error)
		{
			error = null;
			server_weapon_removeArgs server_weapon_removeArgs2 = new server_weapon_removeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = server_weapon_removeArgs2;
			return true;
		}
	}

	public sealed class server_weaponshop_buyArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_weaponshop_buyArgs dto, out string error)
		{
			error = null;
			server_weaponshop_buyArgs server_weaponshop_buyArgs2 = new server_weaponshop_buyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weaponshop_buyArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weaponshop_buyArgs2.A1 = value2;
			dto = server_weaponshop_buyArgs2;
			return true;
		}
	}

	public sealed class server_weaponshop_buyAmmoArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_weaponshop_buyAmmoArgs dto, out string error)
		{
			error = null;
			server_weaponshop_buyAmmoArgs server_weaponshop_buyAmmoArgs2 = new server_weaponshop_buyAmmoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weaponshop_buyAmmoArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weaponshop_buyAmmoArgs2.A1 = value2;
			dto = server_weaponshop_buyAmmoArgs2;
			return true;
		}
	}

	public sealed class server_weaponshop_buyComponentArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out server_weaponshop_buyComponentArgs dto, out string error)
		{
			error = null;
			server_weaponshop_buyComponentArgs server_weaponshop_buyComponentArgs2 = new server_weaponshop_buyComponentArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weaponshop_buyComponentArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weaponshop_buyComponentArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			server_weaponshop_buyComponentArgs2.A2 = value3;
			dto = server_weaponshop_buyComponentArgs2;
			return true;
		}
	}

	public sealed class server_weaponShotArgs
	{
		public int A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_weaponShotArgs dto, out string error)
		{
			error = null;
			server_weaponShotArgs server_weaponShotArgs2 = new server_weaponShotArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weaponShotArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_weaponShotArgs2.A1 = value2;
			dto = server_weaponShotArgs2;
			return true;
		}
	}

	public sealed class server_weaponShotBatchArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out server_weaponShotBatchArgs dto, out string error)
		{
			error = null;
			server_weaponShotBatchArgs server_weaponShotBatchArgs2 = new server_weaponShotBatchArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_weaponShotBatchArgs2.A0 = value;
			dto = server_weaponShotBatchArgs2;
			return true;
		}
	}

	public sealed class server_wedding_marriedArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out server_wedding_marriedArgs dto, out string error)
		{
			error = null;
			server_wedding_marriedArgs server_wedding_marriedArgs2 = new server_wedding_marriedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			server_wedding_marriedArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			server_wedding_marriedArgs2.A1 = value2;
			dto = server_wedding_marriedArgs2;
			return true;
		}
	}

	public sealed class set_polygonArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out set_polygonArgs dto, out string error)
		{
			error = null;
			set_polygonArgs set_polygonArgs2 = new set_polygonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			set_polygonArgs2.A0 = value;
			dto = set_polygonArgs2;
			return true;
		}
	}

	public sealed class set_tester_modeArgs
	{
		public static bool TryParse(object[] wire, out set_tester_modeArgs dto, out string error)
		{
			error = null;
			set_tester_modeArgs set_tester_modeArgs2 = new set_tester_modeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = set_tester_modeArgs2;
			return true;
		}
	}

	public sealed class set_tester_mode_radiusArgs
	{
		public static bool TryParse(object[] wire, out set_tester_mode_radiusArgs dto, out string error)
		{
			error = null;
			set_tester_mode_radiusArgs set_tester_mode_radiusArgs2 = new set_tester_mode_radiusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = set_tester_mode_radiusArgs2;
			return true;
		}
	}

	public sealed class set_whisperArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out set_whisperArgs dto, out string error)
		{
			error = null;
			set_whisperArgs set_whisperArgs2 = new set_whisperArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			set_whisperArgs2.A0 = value;
			dto = set_whisperArgs2;
			return true;
		}
	}

	public sealed class setadminArgs
	{
		public static bool TryParse(object[] wire, out setadminArgs dto, out string error)
		{
			error = null;
			setadminArgs setadminArgs2 = new setadminArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setadminArgs2;
			return true;
		}
	}

	public sealed class setanameArgs
	{
		public static bool TryParse(object[] wire, out setanameArgs dto, out string error)
		{
			error = null;
			setanameArgs setanameArgs2 = new setanameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setanameArgs2;
			return true;
		}
	}

	public sealed class setarArgs
	{
		public static bool TryParse(object[] wire, out setarArgs dto, out string error)
		{
			error = null;
			setarArgs setarArgs2 = new setarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setarArgs2;
			return true;
		}
	}

	public sealed class setauctiontimeArgs
	{
		public static bool TryParse(object[] wire, out setauctiontimeArgs dto, out string error)
		{
			error = null;
			setauctiontimeArgs setauctiontimeArgs2 = new setauctiontimeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setauctiontimeArgs2;
			return true;
		}
	}

	public sealed class setBindToKeyArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out setBindToKeyArgs dto, out string error)
		{
			error = null;
			setBindToKeyArgs setBindToKeyArgs2 = new setBindToKeyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			setBindToKeyArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = setBindToKeyArgs2;
			return true;
		}
	}

	public sealed class setbizmafiaArgs
	{
		public static bool TryParse(object[] wire, out setbizmafiaArgs dto, out string error)
		{
			error = null;
			setbizmafiaArgs setbizmafiaArgs2 = new setbizmafiaArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setbizmafiaArgs2;
			return true;
		}
	}

	public sealed class setbliporgArgs
	{
		public static bool TryParse(object[] wire, out setbliporgArgs dto, out string error)
		{
			error = null;
			setbliporgArgs setbliporgArgs2 = new setbliporgArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setbliporgArgs2;
			return true;
		}
	}

	public sealed class setcolourArgs
	{
		public static bool TryParse(object[] wire, out setcolourArgs dto, out string error)
		{
			error = null;
			setcolourArgs setcolourArgs2 = new setcolourArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setcolourArgs2;
			return true;
		}
	}

	public sealed class setCruiseSpeedArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out setCruiseSpeedArgs dto, out string error)
		{
			error = null;
			setCruiseSpeedArgs setCruiseSpeedArgs2 = new setCruiseSpeedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			setCruiseSpeedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = setCruiseSpeedArgs2;
			return true;
		}
	}

	public sealed class setdimArgs
	{
		public static bool TryParse(object[] wire, out setdimArgs dto, out string error)
		{
			error = null;
			setdimArgs setdimArgs2 = new setdimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setdimArgs2;
			return true;
		}
	}

	public sealed class setdimcarArgs
	{
		public static bool TryParse(object[] wire, out setdimcarArgs dto, out string error)
		{
			error = null;
			setdimcarArgs setdimcarArgs2 = new setdimcarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setdimcarArgs2;
			return true;
		}
	}

	public sealed class setfamilyArgs
	{
		public static bool TryParse(object[] wire, out setfamilyArgs dto, out string error)
		{
			error = null;
			setfamilyArgs setfamilyArgs2 = new setfamilyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setfamilyArgs2;
			return true;
		}
	}

	public sealed class setfamilynameArgs
	{
		public static bool TryParse(object[] wire, out setfamilynameArgs dto, out string error)
		{
			error = null;
			setfamilynameArgs setfamilynameArgs2 = new setfamilynameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setfamilynameArgs2;
			return true;
		}
	}

	public sealed class setfractunArgs
	{
		public static bool TryParse(object[] wire, out setfractunArgs dto, out string error)
		{
			error = null;
			setfractunArgs setfractunArgs2 = new setfractunArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setfractunArgs2;
			return true;
		}
	}

	public sealed class setfracvehArgs
	{
		public static bool TryParse(object[] wire, out setfracvehArgs dto, out string error)
		{
			error = null;
			setfracvehArgs setfracvehArgs2 = new setfracvehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setfracvehArgs2;
			return true;
		}
	}

	public sealed class setgarageArgs
	{
		public static bool TryParse(object[] wire, out setgarageArgs dto, out string error)
		{
			error = null;
			setgarageArgs setgarageArgs2 = new setgarageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setgarageArgs2;
			return true;
		}
	}

	public sealed class sethpArgs
	{
		public static bool TryParse(object[] wire, out sethpArgs dto, out string error)
		{
			error = null;
			sethpArgs sethpArgs2 = new sethpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sethpArgs2;
			return true;
		}
	}

	public sealed class setHUDVisibleArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out setHUDVisibleArgs dto, out string error)
		{
			error = null;
			setHUDVisibleArgs setHUDVisibleArgs2 = new setHUDVisibleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			setHUDVisibleArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = setHUDVisibleArgs2;
			return true;
		}
	}

	public sealed class sethungerArgs
	{
		public static bool TryParse(object[] wire, out sethungerArgs dto, out string error)
		{
			error = null;
			sethungerArgs sethungerArgs2 = new sethungerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sethungerArgs2;
			return true;
		}
	}

	public sealed class setleaderArgs
	{
		public static bool TryParse(object[] wire, out setleaderArgs dto, out string error)
		{
			error = null;
			setleaderArgs setleaderArgs2 = new setleaderArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setleaderArgs2;
			return true;
		}
	}

	public sealed class setleader_offline_minArgs
	{
		public static bool TryParse(object[] wire, out setleader_offline_minArgs dto, out string error)
		{
			error = null;
			setleader_offline_minArgs setleader_offline_minArgs2 = new setleader_offline_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setleader_offline_minArgs2;
			return true;
		}
	}

	public sealed class setleader_self_rankArgs
	{
		public static bool TryParse(object[] wire, out setleader_self_rankArgs dto, out string error)
		{
			error = null;
			setleader_self_rankArgs setleader_self_rankArgs2 = new setleader_self_rankArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setleader_self_rankArgs2;
			return true;
		}
	}

	public sealed class setleader_senior_minArgs
	{
		public static bool TryParse(object[] wire, out setleader_senior_minArgs dto, out string error)
		{
			error = null;
			setleader_senior_minArgs setleader_senior_minArgs2 = new setleader_senior_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setleader_senior_minArgs2;
			return true;
		}
	}

	public sealed class setmicrophoneArgs
	{
		public static bool TryParse(object[] wire, out setmicrophoneArgs dto, out string error)
		{
			error = null;
			setmicrophoneArgs setmicrophoneArgs2 = new setmicrophoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setmicrophoneArgs2;
			return true;
		}
	}

	public sealed class setnameArgs
	{
		public static bool TryParse(object[] wire, out setnameArgs dto, out string error)
		{
			error = null;
			setnameArgs setnameArgs2 = new setnameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setnameArgs2;
			return true;
		}
	}

	public sealed class setname_applyArgs
	{
		public static bool TryParse(object[] wire, out setname_applyArgs dto, out string error)
		{
			error = null;
			setname_applyArgs setname_applyArgs2 = new setname_applyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setname_applyArgs2;
			return true;
		}
	}

	public sealed class setname_offline_applyArgs
	{
		public static bool TryParse(object[] wire, out setname_offline_applyArgs dto, out string error)
		{
			error = null;
			setname_offline_applyArgs setname_offline_applyArgs2 = new setname_offline_applyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setname_offline_applyArgs2;
			return true;
		}
	}

	public sealed class setnameoffArgs
	{
		public static bool TryParse(object[] wire, out setnameoffArgs dto, out string error)
		{
			error = null;
			setnameoffArgs setnameoffArgs2 = new setnameoffArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setnameoffArgs2;
			return true;
		}
	}

	public sealed class setneedsArgs
	{
		public static bool TryParse(object[] wire, out setneedsArgs dto, out string error)
		{
			error = null;
			setneedsArgs setneedsArgs2 = new setneedsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setneedsArgs2;
			return true;
		}
	}

	public sealed class setparkplaceArgs
	{
		public static bool TryParse(object[] wire, out setparkplaceArgs dto, out string error)
		{
			error = null;
			setparkplaceArgs setparkplaceArgs2 = new setparkplaceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setparkplaceArgs2;
			return true;
		}
	}

	public sealed class setprodArgs
	{
		public static bool TryParse(object[] wire, out setprodArgs dto, out string error)
		{
			error = null;
			setprodArgs setprodArgs2 = new setprodArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setprodArgs2;
			return true;
		}
	}

	public sealed class setproductbyindexArgs
	{
		public static bool TryParse(object[] wire, out setproductbyindexArgs dto, out string error)
		{
			error = null;
			setproductbyindexArgs setproductbyindexArgs2 = new setproductbyindexArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setproductbyindexArgs2;
			return true;
		}
	}

	public sealed class setresstockArgs
	{
		public static bool TryParse(object[] wire, out setresstockArgs dto, out string error)
		{
			error = null;
			setresstockArgs setresstockArgs2 = new setresstockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setresstockArgs2;
			return true;
		}
	}

	public sealed class setskinArgs
	{
		public static bool TryParse(object[] wire, out setskinArgs dto, out string error)
		{
			error = null;
			setskinArgs setskinArgs2 = new setskinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setskinArgs2;
			return true;
		}
	}

	public sealed class setStockArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out setStockArgs dto, out string error)
		{
			error = null;
			setStockArgs setStockArgs2 = new setStockArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			setStockArgs2.A0 = value;
			dto = setStockArgs2;
			return true;
		}
	}

	public sealed class setthirstArgs
	{
		public static bool TryParse(object[] wire, out setthirstArgs dto, out string error)
		{
			error = null;
			setthirstArgs setthirstArgs2 = new setthirstArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setthirstArgs2;
			return true;
		}
	}

	public sealed class settings_deviceSecret_txtArgs
	{
		public static bool TryParse(object[] wire, out settings_deviceSecret_txtArgs dto, out string error)
		{
			error = null;
			settings_deviceSecret_txtArgs settings_deviceSecret_txtArgs2 = new settings_deviceSecret_txtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = settings_deviceSecret_txtArgs2;
			return true;
		}
	}

	public sealed class settings_greenZones_jsonArgs
	{
		public static bool TryParse(object[] wire, out settings_greenZones_jsonArgs dto, out string error)
		{
			error = null;
			settings_greenZones_jsonArgs settings_greenZones_jsonArgs2 = new settings_greenZones_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = settings_greenZones_jsonArgs2;
			return true;
		}
	}

	public sealed class setTrafficArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out setTrafficArgs dto, out string error)
		{
			error = null;
			setTrafficArgs setTrafficArgs2 = new setTrafficArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			setTrafficArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = setTrafficArgs2;
			return true;
		}
	}

	public sealed class setvehcordArgs
	{
		public static bool TryParse(object[] wire, out setvehcordArgs dto, out string error)
		{
			error = null;
			setvehcordArgs setvehcordArgs2 = new setvehcordArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setvehcordArgs2;
			return true;
		}
	}

	public sealed class setvehdirtArgs
	{
		public static bool TryParse(object[] wire, out setvehdirtArgs dto, out string error)
		{
			error = null;
			setvehdirtArgs setvehdirtArgs2 = new setvehdirtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = setvehdirtArgs2;
			return true;
		}
	}

	public sealed class sever_events_buyItemArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out sever_events_buyItemArgs dto, out string error)
		{
			error = null;
			sever_events_buyItemArgs sever_events_buyItemArgs2 = new sever_events_buyItemArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sever_events_buyItemArgs2.A0 = value;
			dto = sever_events_buyItemArgs2;
			return true;
		}
	}

	public sealed class shardbanArgs
	{
		public static bool TryParse(object[] wire, out shardbanArgs dto, out string error)
		{
			error = null;
			shardbanArgs shardbanArgs2 = new shardbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = shardbanArgs2;
			return true;
		}
	}

	public sealed class SHAXT_ANIM_GENArgs
	{
		public static bool TryParse(object[] wire, out SHAXT_ANIM_GENArgs dto, out string error)
		{
			error = null;
			SHAXT_ANIM_GENArgs sHAXT_ANIM_GENArgs = new SHAXT_ANIM_GENArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sHAXT_ANIM_GENArgs;
			return true;
		}
	}

	public sealed class shaxta_clicksyncArgs
	{
		public static bool TryParse(object[] wire, out shaxta_clicksyncArgs dto, out string error)
		{
			error = null;
			shaxta_clicksyncArgs shaxta_clicksyncArgs2 = new shaxta_clicksyncArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = shaxta_clicksyncArgs2;
			return true;
		}
	}

	public sealed class shaxta_close_minigameArgs
	{
		public static bool TryParse(object[] wire, out shaxta_close_minigameArgs dto, out string error)
		{
			error = null;
			shaxta_close_minigameArgs shaxta_close_minigameArgs2 = new shaxta_close_minigameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = shaxta_close_minigameArgs2;
			return true;
		}
	}

	public sealed class shopArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out shopArgs dto, out string error)
		{
			error = null;
			shopArgs shopArgs2 = new shopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			shopArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = shopArgs2;
			return true;
		}
	}

	public sealed class showHUDArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out showHUDArgs dto, out string error)
		{
			error = null;
			showHUDArgs showHUDArgs2 = new showHUDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			showHUDArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = showHUDArgs2;
			return true;
		}
	}

	public sealed class sideArgs
	{
		public static bool TryParse(object[] wire, out sideArgs dto, out string error)
		{
			error = null;
			sideArgs sideArgs2 = new sideArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sideArgs2;
			return true;
		}
	}

	public sealed class signinArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out signinArgs dto, out string error)
		{
			error = null;
			signinArgs signinArgs2 = new signinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			signinArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			signinArgs2.A1 = value2;
			dto = signinArgs2;
			return true;
		}
	}

	public sealed class signin_totpArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out signin_totpArgs dto, out string error)
		{
			error = null;
			signin_totpArgs signin_totpArgs2 = new signin_totpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			signin_totpArgs2.A0 = value;
			dto = signin_totpArgs2;
			return true;
		}
	}

	public sealed class signin_totp_cancelArgs
	{
		public static bool TryParse(object[] wire, out signin_totp_cancelArgs dto, out string error)
		{
			error = null;
			signin_totp_cancelArgs signin_totp_cancelArgs2 = new signin_totp_cancelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = signin_totp_cancelArgs2;
			return true;
		}
	}

	public sealed class signupArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out signupArgs dto, out string error)
		{
			error = null;
			signupArgs signupArgs2 = new signupArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			signupArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			signupArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			signupArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			signupArgs2.A3 = value4;
			dto = signupArgs2;
			return true;
		}
	}

	public sealed class SitWalkSyleArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out SitWalkSyleArgs dto, out string error)
		{
			error = null;
			SitWalkSyleArgs sitWalkSyleArgs = new SitWalkSyleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			sitWalkSyleArgs.A0 = value;
			dto = sitWalkSyleArgs;
			return true;
		}
	}

	public sealed class skickArgs
	{
		public static bool TryParse(object[] wire, out skickArgs dto, out string error)
		{
			error = null;
			skickArgs skickArgs2 = new skickArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = skickArgs2;
			return true;
		}
	}

	public sealed class skinArgs
	{
		public static bool TryParse(object[] wire, out skinArgs dto, out string error)
		{
			error = null;
			skinArgs skinArgs2 = new skinArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = skinArgs2;
			return true;
		}
	}

	public sealed class skin_custom_hash_minArgs
	{
		public static bool TryParse(object[] wire, out skin_custom_hash_minArgs dto, out string error)
		{
			error = null;
			skin_custom_hash_minArgs skin_custom_hash_minArgs2 = new skin_custom_hash_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = skin_custom_hash_minArgs2;
			return true;
		}
	}

	public sealed class skipquestArgs
	{
		public static bool TryParse(object[] wire, out skipquestArgs dto, out string error)
		{
			error = null;
			skipquestArgs skipquestArgs2 = new skipquestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = skipquestArgs2;
			return true;
		}
	}

	public sealed class slapArgs
	{
		public static bool TryParse(object[] wire, out slapArgs dto, out string error)
		{
			error = null;
			slapArgs slapArgs2 = new slapArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = slapArgs2;
			return true;
		}
	}

	public sealed class SnakeArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out SnakeArgs dto, out string error)
		{
			error = null;
			SnakeArgs snakeArgs = new SnakeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			snakeArgs.A0 = value;
			dto = snakeArgs;
			return true;
		}
	}

	public sealed class softcheckArgs
	{
		public static bool TryParse(object[] wire, out softcheckArgs dto, out string error)
		{
			error = null;
			softcheckArgs softcheckArgs2 = new softcheckArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = softcheckArgs2;
			return true;
		}
	}

	public sealed class sounds_playAmbientArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out sounds_playAmbientArgs dto, out string error)
		{
			error = null;
			sounds_playAmbientArgs sounds_playAmbientArgs2 = new sounds_playAmbientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sounds_playAmbientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			sounds_playAmbientArgs2.A1 = value;
			dto = sounds_playAmbientArgs2;
			return true;
		}
	}

	public sealed class sounds_playInterfaceArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out sounds_playInterfaceArgs dto, out string error)
		{
			error = null;
			sounds_playInterfaceArgs sounds_playInterfaceArgs2 = new sounds_playInterfaceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sounds_playInterfaceArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			sounds_playInterfaceArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			sounds_playInterfaceArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = sounds_playInterfaceArgs2;
			return true;
		}
	}

	public sealed class sounds_playQuestArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out sounds_playQuestArgs dto, out string error)
		{
			error = null;
			sounds_playQuestArgs sounds_playQuestArgs2 = new sounds_playQuestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sounds_playQuestArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			sounds_playQuestArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = sounds_playQuestArgs2;
			return true;
		}
	}

	public sealed class sounds_stopQuestArgs
	{
		public static bool TryParse(object[] wire, out sounds_stopQuestArgs dto, out string error)
		{
			error = null;
			sounds_stopQuestArgs sounds_stopQuestArgs2 = new sounds_stopQuestArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sounds_stopQuestArgs2;
			return true;
		}
	}

	public sealed class sounds_volume2DRadioArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out sounds_volume2DRadioArgs dto, out string error)
		{
			error = null;
			sounds_volume2DRadioArgs sounds_volume2DRadioArgs2 = new sounds_volume2DRadioArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			sounds_volume2DRadioArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = sounds_volume2DRadioArgs2;
			return true;
		}
	}

	public sealed class spawnArgs
	{
		public static bool TryParse(object[] wire, out spawnArgs dto, out string error)
		{
			error = null;
			spawnArgs spawnArgs2 = new spawnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = spawnArgs2;
			return true;
		}
	}

	public sealed class SpectateReparkArgs
	{
		public static bool TryParse(object[] wire, out SpectateReparkArgs dto, out string error)
		{
			error = null;
			SpectateReparkArgs spectateReparkArgs = new SpectateReparkArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = spectateReparkArgs;
			return true;
		}
	}

	public sealed class SpectateSelectArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out SpectateSelectArgs dto, out string error)
		{
			error = null;
			SpectateSelectArgs spectateSelectArgs = new SpectateSelectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			spectateSelectArgs.A0 = value;
			dto = spectateSelectArgs;
			return true;
		}
	}

	public sealed class spvehArgs
	{
		public static bool TryParse(object[] wire, out spvehArgs dto, out string error)
		{
			error = null;
			spvehArgs spvehArgs2 = new spvehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = spvehArgs2;
			return true;
		}
	}

	public sealed class spvehidArgs
	{
		public static bool TryParse(object[] wire, out spvehidArgs dto, out string error)
		{
			error = null;
			spvehidArgs spvehidArgs2 = new spvehidArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = spvehidArgs2;
			return true;
		}
	}

	public sealed class spvehsArgs
	{
		public static bool TryParse(object[] wire, out spvehsArgs dto, out string error)
		{
			error = null;
			spvehsArgs spvehsArgs2 = new spvehsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = spvehsArgs2;
			return true;
		}
	}

	public sealed class srcArgs
	{
		public static bool TryParse(object[] wire, out srcArgs dto, out string error)
		{
			error = null;
			srcArgs srcArgs2 = new srcArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = srcArgs2;
			return true;
		}
	}

	public sealed class SRV_CL_OverlayMessageArgs
	{
		public static bool TryParse(object[] wire, out SRV_CL_OverlayMessageArgs dto, out string error)
		{
			error = null;
			SRV_CL_OverlayMessageArgs sRV_CL_OverlayMessageArgs = new SRV_CL_OverlayMessageArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sRV_CL_OverlayMessageArgs;
			return true;
		}
	}

	public sealed class startcamArgs
	{
		public static bool TryParse(object[] wire, out startcamArgs dto, out string error)
		{
			error = null;
			startcamArgs startcamArgs2 = new startcamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startcamArgs2;
			return true;
		}
	}

	public sealed class startcontArgs
	{
		public static bool TryParse(object[] wire, out startcontArgs dto, out string error)
		{
			error = null;
			startcontArgs startcontArgs2 = new startcontArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startcontArgs2;
			return true;
		}
	}

	public sealed class starteffectArgs
	{
		public static bool TryParse(object[] wire, out starteffectArgs dto, out string error)
		{
			error = null;
			starteffectArgs starteffectArgs2 = new starteffectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = starteffectArgs2;
			return true;
		}
	}

	public sealed class startmatwarsArgs
	{
		public static bool TryParse(object[] wire, out startmatwarsArgs dto, out string error)
		{
			error = null;
			startmatwarsArgs startmatwarsArgs2 = new startmatwarsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startmatwarsArgs2;
			return true;
		}
	}

	public sealed class startmpArgs
	{
		public static bool TryParse(object[] wire, out startmpArgs dto, out string error)
		{
			error = null;
			startmpArgs startmpArgs2 = new startmpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startmpArgs2;
			return true;
		}
	}

	public sealed class startpostavkaArgs
	{
		public static bool TryParse(object[] wire, out startpostavkaArgs dto, out string error)
		{
			error = null;
			startpostavkaArgs startpostavkaArgs2 = new startpostavkaArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startpostavkaArgs2;
			return true;
		}
	}

	public sealed class StartPushVehicleArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out StartPushVehicleArgs dto, out string error)
		{
			error = null;
			StartPushVehicleArgs startPushVehicleArgs = new StartPushVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			startPushVehicleArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = startPushVehicleArgs;
			return true;
		}
	}

	public sealed class startRollArgs
	{
		public static bool TryParse(object[] wire, out startRollArgs dto, out string error)
		{
			error = null;
			startRollArgs startRollArgs2 = new startRollArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = startRollArgs2;
			return true;
		}
	}

	public sealed class starttainikiArgs
	{
		public static bool TryParse(object[] wire, out starttainikiArgs dto, out string error)
		{
			error = null;
			starttainikiArgs starttainikiArgs2 = new starttainikiArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = starttainikiArgs2;
			return true;
		}
	}

	public sealed class startWelcomeCutsceneArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out startWelcomeCutsceneArgs dto, out string error)
		{
			error = null;
			startWelcomeCutsceneArgs startWelcomeCutsceneArgs2 = new startWelcomeCutsceneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			startWelcomeCutsceneArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			startWelcomeCutsceneArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = startWelcomeCutsceneArgs2;
			return true;
		}
	}

	public sealed class staticAttachments_AddArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out staticAttachments_AddArgs dto, out string error)
		{
			error = null;
			staticAttachments_AddArgs staticAttachments_AddArgs2 = new staticAttachments_AddArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			staticAttachments_AddArgs2.A0 = value;
			dto = staticAttachments_AddArgs2;
			return true;
		}
	}

	public sealed class staticAttachments_RemoveArgs
	{
		public string A0 { get; set; }

		public static bool TryParse(object[] wire, out staticAttachments_RemoveArgs dto, out string error)
		{
			error = null;
			staticAttachments_RemoveArgs staticAttachments_RemoveArgs2 = new staticAttachments_RemoveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			staticAttachments_RemoveArgs2.A0 = value;
			dto = staticAttachments_RemoveArgs2;
			return true;
		}
	}

	public sealed class staticAttachments_SaveArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public string A3 { get; set; }

		public static bool TryParse(object[] wire, out staticAttachments_SaveArgs dto, out string error)
		{
			error = null;
			staticAttachments_SaveArgs staticAttachments_SaveArgs2 = new staticAttachments_SaveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			staticAttachments_SaveArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			staticAttachments_SaveArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			staticAttachments_SaveArgs2.A2 = value3;
			if (!TryString(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			staticAttachments_SaveArgs2.A3 = value4;
			dto = staticAttachments_SaveArgs2;
			return true;
		}
	}

	public sealed class statsArgs
	{
		public static bool TryParse(object[] wire, out statsArgs dto, out string error)
		{
			error = null;
			statsArgs statsArgs2 = new statsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = statsArgs2;
			return true;
		}
	}

	public sealed class stockAmountArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out stockAmountArgs dto, out string error)
		{
			error = null;
			stockAmountArgs stockAmountArgs2 = new stockAmountArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			stockAmountArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			stockAmountArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			stockAmountArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = stockAmountArgs2;
			return true;
		}
	}

	public sealed class stockExitArgs
	{
		public static bool TryParse(object[] wire, out stockExitArgs dto, out string error)
		{
			error = null;
			stockExitArgs stockExitArgs2 = new stockExitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stockExitArgs2;
			return true;
		}
	}

	public sealed class stockOperateArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public int A2 { get; set; }

		public static bool TryParse(object[] wire, out stockOperateArgs dto, out string error)
		{
			error = null;
			stockOperateArgs stockOperateArgs2 = new stockOperateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			stockOperateArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			stockOperateArgs2.A1 = value2;
			if (!TryInt(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			stockOperateArgs2.A2 = value3;
			dto = stockOperateArgs2;
			return true;
		}
	}

	public sealed class stockPutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out stockPutArgs dto, out string error)
		{
			error = null;
			stockPutArgs stockPutArgs2 = new stockPutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			stockPutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = stockPutArgs2;
			return true;
		}
	}

	public sealed class stockTakeArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out stockTakeArgs dto, out string error)
		{
			error = null;
			stockTakeArgs stockTakeArgs2 = new stockTakeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			stockTakeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = stockTakeArgs2;
			return true;
		}
	}

	public sealed class stopAndStartScreenEffectArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public static bool TryParse(object[] wire, out stopAndStartScreenEffectArgs dto, out string error)
		{
			error = null;
			stopAndStartScreenEffectArgs stopAndStartScreenEffectArgs2 = new stopAndStartScreenEffectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			stopAndStartScreenEffectArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			stopAndStartScreenEffectArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			stopAndStartScreenEffectArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			stopAndStartScreenEffectArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			dto = stopAndStartScreenEffectArgs2;
			return true;
		}
	}

	public sealed class stopeffectArgs
	{
		public static bool TryParse(object[] wire, out stopeffectArgs dto, out string error)
		{
			error = null;
			stopeffectArgs stopeffectArgs2 = new stopeffectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stopeffectArgs2;
			return true;
		}
	}

	public sealed class stopmatwarsArgs
	{
		public static bool TryParse(object[] wire, out stopmatwarsArgs dto, out string error)
		{
			error = null;
			stopmatwarsArgs stopmatwarsArgs2 = new stopmatwarsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stopmatwarsArgs2;
			return true;
		}
	}

	public sealed class stopmpArgs
	{
		public static bool TryParse(object[] wire, out stopmpArgs dto, out string error)
		{
			error = null;
			stopmpArgs stopmpArgs2 = new stopmpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stopmpArgs2;
			return true;
		}
	}

	public sealed class StopPushVehicleArgs
	{
		public static bool TryParse(object[] wire, out StopPushVehicleArgs dto, out string error)
		{
			error = null;
			StopPushVehicleArgs stopPushVehicleArgs = new StopPushVehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stopPushVehicleArgs;
			return true;
		}
	}

	public sealed class stopTimeArgs
	{
		public static bool TryParse(object[] wire, out stopTimeArgs dto, out string error)
		{
			error = null;
			stopTimeArgs stopTimeArgs2 = new stopTimeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = stopTimeArgs2;
			return true;
		}
	}

	public sealed class sttArgs
	{
		public static bool TryParse(object[] wire, out sttArgs dto, out string error)
		{
			error = null;
			sttArgs sttArgs2 = new sttArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sttArgs2;
			return true;
		}
	}

	public sealed class SUPPLIER_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out SUPPLIER_RENT_PEDArgs dto, out string error)
		{
			error = null;
			SUPPLIER_RENT_PEDArgs sUPPLIER_RENT_PEDArgs = new SUPPLIER_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = sUPPLIER_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class supplydumpArgs
	{
		public static bool TryParse(object[] wire, out supplydumpArgs dto, out string error)
		{
			error = null;
			supplydumpArgs supplydumpArgs2 = new supplydumpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplydumpArgs2;
			return true;
		}
	}

	public sealed class supplyforceendArgs
	{
		public static bool TryParse(object[] wire, out supplyforceendArgs dto, out string error)
		{
			error = null;
			supplyforceendArgs supplyforceendArgs2 = new supplyforceendArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplyforceendArgs2;
			return true;
		}
	}

	public sealed class supplymaxplayersArgs
	{
		public static bool TryParse(object[] wire, out supplymaxplayersArgs dto, out string error)
		{
			error = null;
			supplymaxplayersArgs supplymaxplayersArgs2 = new supplymaxplayersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplymaxplayersArgs2;
			return true;
		}
	}

	public sealed class supplyrkArgs
	{
		public static bool TryParse(object[] wire, out supplyrkArgs dto, out string error)
		{
			error = null;
			supplyrkArgs supplyrkArgs2 = new supplyrkArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplyrkArgs2;
			return true;
		}
	}

	public sealed class supplyrklimitArgs
	{
		public static bool TryParse(object[] wire, out supplyrklimitArgs dto, out string error)
		{
			error = null;
			supplyrklimitArgs supplyrklimitArgs2 = new supplyrklimitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplyrklimitArgs2;
			return true;
		}
	}

	public sealed class supplysettingsArgs
	{
		public static bool TryParse(object[] wire, out supplysettingsArgs dto, out string error)
		{
			error = null;
			supplysettingsArgs supplysettingsArgs2 = new supplysettingsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplysettingsArgs2;
			return true;
		}
	}

	public sealed class supplystatusArgs
	{
		public static bool TryParse(object[] wire, out supplystatusArgs dto, out string error)
		{
			error = null;
			supplystatusArgs supplystatusArgs2 = new supplystatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = supplystatusArgs2;
			return true;
		}
	}

	public sealed class svhArgs
	{
		public static bool TryParse(object[] wire, out svhArgs dto, out string error)
		{
			error = null;
			svhArgs svhArgs2 = new svhArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = svhArgs2;
			return true;
		}
	}

	public sealed class svmArgs
	{
		public static bool TryParse(object[] wire, out svmArgs dto, out string error)
		{
			error = null;
			svmArgs svmArgs2 = new svmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = svmArgs2;
			return true;
		}
	}

	public sealed class svnArgs
	{
		public static bool TryParse(object[] wire, out svnArgs dto, out string error)
		{
			error = null;
			svnArgs svnArgs2 = new svnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = svnArgs2;
			return true;
		}
	}

	public sealed class syncSirenSoundArgs
	{
		public static bool TryParse(object[] wire, out syncSirenSoundArgs dto, out string error)
		{
			error = null;
			syncSirenSoundArgs syncSirenSoundArgs2 = new syncSirenSoundArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = syncSirenSoundArgs2;
			return true;
		}
	}

	public sealed class syncWaypointArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public static bool TryParse(object[] wire, out syncWaypointArgs dto, out string error)
		{
			error = null;
			syncWaypointArgs syncWaypointArgs2 = new syncWaypointArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			syncWaypointArgs2.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			syncWaypointArgs2.A1 = value2;
			dto = syncWaypointArgs2;
			return true;
		}
	}

	public sealed class szstateArgs
	{
		public static bool TryParse(object[] wire, out szstateArgs dto, out string error)
		{
			error = null;
			szstateArgs szstateArgs2 = new szstateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = szstateArgs2;
			return true;
		}
	}

	public sealed class szstateglobalArgs
	{
		public static bool TryParse(object[] wire, out szstateglobalArgs dto, out string error)
		{
			error = null;
			szstateglobalArgs szstateglobalArgs2 = new szstateglobalArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = szstateglobalArgs2;
			return true;
		}
	}

	public sealed class ta1Args
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out ta1Args dto, out string error)
		{
			error = null;
			ta1Args ta1Args2 = new ta1Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			ta1Args2.A0 = ((wire.Length != 0) ? wire[0] : null);
			ta1Args2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = ta1Args2;
			return true;
		}
	}

	public sealed class ta2Args
	{
		public static bool TryParse(object[] wire, out ta2Args dto, out string error)
		{
			error = null;
			ta2Args ta2Args2 = new ta2Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ta2Args2;
			return true;
		}
	}

	public sealed class ta3Args
	{
		public static bool TryParse(object[] wire, out ta3Args dto, out string error)
		{
			error = null;
			ta3Args ta3Args2 = new ta3Args();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ta3Args2;
			return true;
		}
	}

	public sealed class tabletKitsArgs
	{
		public static bool TryParse(object[] wire, out tabletKitsArgs dto, out string error)
		{
			error = null;
			tabletKitsArgs tabletKitsArgs2 = new tabletKitsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tabletKitsArgs2;
			return true;
		}
	}

	public sealed class takecamArgs
	{
		public static bool TryParse(object[] wire, out takecamArgs dto, out string error)
		{
			error = null;
			takecamArgs takecamArgs2 = new takecamArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takecamArgs2;
			return true;
		}
	}

	public sealed class TakeDayAwardArgs
	{
		public static bool TryParse(object[] wire, out TakeDayAwardArgs dto, out string error)
		{
			error = null;
			TakeDayAwardArgs takeDayAwardArgs = new TakeDayAwardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takeDayAwardArgs;
			return true;
		}
	}

	public sealed class takemaskArgs
	{
		public static bool TryParse(object[] wire, out takemaskArgs dto, out string error)
		{
			error = null;
			takemaskArgs takemaskArgs2 = new takemaskArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takemaskArgs2;
			return true;
		}
	}

	public sealed class takeoffatmArgs
	{
		public static bool TryParse(object[] wire, out takeoffatmArgs dto, out string error)
		{
			error = null;
			takeoffatmArgs takeoffatmArgs2 = new takeoffatmArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takeoffatmArgs2;
			return true;
		}
	}

	public sealed class takeoffbizArgs
	{
		public static bool TryParse(object[] wire, out takeoffbizArgs dto, out string error)
		{
			error = null;
			takeoffbizArgs takeoffbizArgs2 = new takeoffbizArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takeoffbizArgs2;
			return true;
		}
	}

	public sealed class TakeWalkieTalkie_serverArgs
	{
		public static bool TryParse(object[] wire, out TakeWalkieTalkie_serverArgs dto, out string error)
		{
			error = null;
			TakeWalkieTalkie_serverArgs takeWalkieTalkie_serverArgs = new TakeWalkieTalkie_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takeWalkieTalkie_serverArgs;
			return true;
		}
	}

	public sealed class TakeWeaponArgs
	{
		public bool A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out TakeWeaponArgs dto, out string error)
		{
			error = null;
			TakeWeaponArgs takeWeaponArgs = new TakeWeaponArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			takeWeaponArgs.A0 = value;
			if (!TryBool(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			takeWeaponArgs.A1 = value2;
			dto = takeWeaponArgs;
			return true;
		}
	}

	public sealed class TakeWeekAwardArgs
	{
		public static bool TryParse(object[] wire, out TakeWeekAwardArgs dto, out string error)
		{
			error = null;
			TakeWeekAwardArgs takeWeekAwardArgs = new TakeWeekAwardArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = takeWeekAwardArgs;
			return true;
		}
	}

	public sealed class tanks_createLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public static bool TryParse(object[] wire, out tanks_createLobby_clientArgs dto, out string error)
		{
			error = null;
			tanks_createLobby_clientArgs tanks_createLobby_clientArgs2 = new tanks_createLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			tanks_createLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			tanks_createLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			tanks_createLobby_clientArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			tanks_createLobby_clientArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			dto = tanks_createLobby_clientArgs2;
			return true;
		}
	}

	public sealed class tanks_createLobby_serverArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public int A3 { get; set; }

		public static bool TryParse(object[] wire, out tanks_createLobby_serverArgs dto, out string error)
		{
			error = null;
			tanks_createLobby_serverArgs tanks_createLobby_serverArgs2 = new tanks_createLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 4)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			tanks_createLobby_serverArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			tanks_createLobby_serverArgs2.A1 = value2;
			if (!TryString(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			tanks_createLobby_serverArgs2.A2 = value3;
			if (!TryInt(wire, 3, out var value4))
			{
				error = "a3";
				dto = null;
				return false;
			}
			tanks_createLobby_serverArgs2.A3 = value4;
			dto = tanks_createLobby_serverArgs2;
			return true;
		}
	}

	public sealed class tanks_joinLobby_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out tanks_joinLobby_clientArgs dto, out string error)
		{
			error = null;
			tanks_joinLobby_clientArgs tanks_joinLobby_clientArgs2 = new tanks_joinLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			tanks_joinLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = tanks_joinLobby_clientArgs2;
			return true;
		}
	}

	public sealed class tanks_joinLobby_serverArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out tanks_joinLobby_serverArgs dto, out string error)
		{
			error = null;
			tanks_joinLobby_serverArgs tanks_joinLobby_serverArgs2 = new tanks_joinLobby_serverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			tanks_joinLobby_serverArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			tanks_joinLobby_serverArgs2.A1 = value2;
			dto = tanks_joinLobby_serverArgs2;
			return true;
		}
	}

	public sealed class tanks_joinPrivateLobby_clientArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out tanks_joinPrivateLobby_clientArgs dto, out string error)
		{
			error = null;
			tanks_joinPrivateLobby_clientArgs tanks_joinPrivateLobby_clientArgs2 = new tanks_joinPrivateLobby_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			tanks_joinPrivateLobby_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			tanks_joinPrivateLobby_clientArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = tanks_joinPrivateLobby_clientArgs2;
			return true;
		}
	}

	public sealed class TanksUpdateServerPlayersInLobbyMenuListArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out TanksUpdateServerPlayersInLobbyMenuListArgs dto, out string error)
		{
			error = null;
			TanksUpdateServerPlayersInLobbyMenuListArgs tanksUpdateServerPlayersInLobbyMenuListArgs = new TanksUpdateServerPlayersInLobbyMenuListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			tanksUpdateServerPlayersInLobbyMenuListArgs.A0 = value;
			dto = tanksUpdateServerPlayersInLobbyMenuListArgs;
			return true;
		}
	}

	public sealed class taskPlayAnimArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public object A3 { get; set; }

		public object A4 { get; set; }

		public object A5 { get; set; }

		public static bool TryParse(object[] wire, out taskPlayAnimArgs dto, out string error)
		{
			error = null;
			taskPlayAnimArgs taskPlayAnimArgs2 = new taskPlayAnimArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			taskPlayAnimArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			taskPlayAnimArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			taskPlayAnimArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			taskPlayAnimArgs2.A3 = ((wire.Length > 3) ? wire[3] : null);
			taskPlayAnimArgs2.A4 = ((wire.Length > 4) ? wire[4] : null);
			taskPlayAnimArgs2.A5 = ((wire.Length > 5) ? wire[5] : null);
			dto = taskPlayAnimArgs2;
			return true;
		}
	}

	public sealed class TAXI_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out TAXI_RENT_PEDArgs dto, out string error)
		{
			error = null;
			TAXI_RENT_PEDArgs tAXI_RENT_PEDArgs = new TAXI_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tAXI_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class TCLArgs
	{
		public static bool TryParse(object[] wire, out TCLArgs dto, out string error)
		{
			error = null;
			TCLArgs tCLArgs = new TCLArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tCLArgs;
			return true;
		}
	}

	public sealed class tcl_ban_deathArgs
	{
		public static bool TryParse(object[] wire, out tcl_ban_deathArgs dto, out string error)
		{
			error = null;
			tcl_ban_deathArgs tcl_ban_deathArgs2 = new tcl_ban_deathArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_ban_deathArgs2;
			return true;
		}
	}

	public sealed class tcl_helpArgs
	{
		public static bool TryParse(object[] wire, out tcl_helpArgs dto, out string error)
		{
			error = null;
			tcl_helpArgs tcl_helpArgs2 = new tcl_helpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_helpArgs2;
			return true;
		}
	}

	public sealed class tcl_inv_clearArgs
	{
		public static bool TryParse(object[] wire, out tcl_inv_clearArgs dto, out string error)
		{
			error = null;
			tcl_inv_clearArgs tcl_inv_clearArgs2 = new tcl_inv_clearArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_inv_clearArgs2;
			return true;
		}
	}

	public sealed class tcl_npc_createArgs
	{
		public static bool TryParse(object[] wire, out tcl_npc_createArgs dto, out string error)
		{
			error = null;
			tcl_npc_createArgs tcl_npc_createArgs2 = new tcl_npc_createArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_npc_createArgs2;
			return true;
		}
	}

	public sealed class tcl_npc_delArgs
	{
		public static bool TryParse(object[] wire, out tcl_npc_delArgs dto, out string error)
		{
			error = null;
			tcl_npc_delArgs tcl_npc_delArgs2 = new tcl_npc_delArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_npc_delArgs2;
			return true;
		}
	}

	public sealed class TCL_NPC_IDArgs
	{
		public static bool TryParse(object[] wire, out TCL_NPC_IDArgs dto, out string error)
		{
			error = null;
			TCL_NPC_IDArgs tCL_NPC_IDArgs = new TCL_NPC_IDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tCL_NPC_IDArgs;
			return true;
		}
	}

	public sealed class tcl_npc_listArgs
	{
		public static bool TryParse(object[] wire, out tcl_npc_listArgs dto, out string error)
		{
			error = null;
			tcl_npc_listArgs tcl_npc_listArgs2 = new tcl_npc_listArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_npc_listArgs2;
			return true;
		}
	}

	public sealed class tcl_startArgs
	{
		public static bool TryParse(object[] wire, out tcl_startArgs dto, out string error)
		{
			error = null;
			tcl_startArgs tcl_startArgs2 = new tcl_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_startArgs2;
			return true;
		}
	}

	public sealed class tcl_stopArgs
	{
		public static bool TryParse(object[] wire, out tcl_stopArgs dto, out string error)
		{
			error = null;
			tcl_stopArgs tcl_stopArgs2 = new tcl_stopArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tcl_stopArgs2;
			return true;
		}
	}

	public sealed class test_happy_callArgs
	{
		public static bool TryParse(object[] wire, out test_happy_callArgs dto, out string error)
		{
			error = null;
			test_happy_callArgs test_happy_callArgs2 = new test_happy_callArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = test_happy_callArgs2;
			return true;
		}
	}

	public sealed class testDriveArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public object A2 { get; set; }

		public static bool TryParse(object[] wire, out testDriveArgs dto, out string error)
		{
			error = null;
			testDriveArgs testDriveArgs2 = new testDriveArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			testDriveArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			testDriveArgs2.A1 = ((wire.Length > 1) ? wire[1] : null);
			testDriveArgs2.A2 = ((wire.Length > 2) ? wire[2] : null);
			dto = testDriveArgs2;
			return true;
		}
	}

	public sealed class testhitmarkerArgs
	{
		public static bool TryParse(object[] wire, out testhitmarkerArgs dto, out string error)
		{
			error = null;
			testhitmarkerArgs testhitmarkerArgs2 = new testhitmarkerArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = testhitmarkerArgs2;
			return true;
		}
	}

	public sealed class tgtArgs
	{
		public static bool TryParse(object[] wire, out tgtArgs dto, out string error)
		{
			error = null;
			tgtArgs tgtArgs2 = new tgtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tgtArgs2;
			return true;
		}
	}

	public sealed class timerlistArgs
	{
		public static bool TryParse(object[] wire, out timerlistArgs dto, out string error)
		{
			error = null;
			timerlistArgs timerlistArgs2 = new timerlistArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = timerlistArgs2;
			return true;
		}
	}

	public sealed class timetable_maid_cleaning_surface_baseArgs
	{
		public static bool TryParse(object[] wire, out timetable_maid_cleaning_surface_baseArgs dto, out string error)
		{
			error = null;
			timetable_maid_cleaning_surface_baseArgs timetable_maid_cleaning_surface_baseArgs2 = new timetable_maid_cleaning_surface_baseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = timetable_maid_cleaning_surface_baseArgs2;
			return true;
		}
	}

	public sealed class totprecoverArgs
	{
		public int A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out totprecoverArgs dto, out string error)
		{
			error = null;
			totprecoverArgs totprecoverArgs2 = new totprecoverArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			totprecoverArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			totprecoverArgs2.A1 = value2;
			dto = totprecoverArgs2;
			return true;
		}
	}

	public sealed class tpbizArgs
	{
		public static bool TryParse(object[] wire, out tpbizArgs dto, out string error)
		{
			error = null;
			tpbizArgs tpbizArgs2 = new tpbizArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tpbizArgs2;
			return true;
		}
	}

	public sealed class tpcArgs
	{
		public static bool TryParse(object[] wire, out tpcArgs dto, out string error)
		{
			error = null;
			tpcArgs tpcArgs2 = new tpcArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tpcArgs2;
			return true;
		}
	}

	public sealed class tpcarArgs
	{
		public static bool TryParse(object[] wire, out tpcarArgs dto, out string error)
		{
			error = null;
			tpcarArgs tpcarArgs2 = new tpcarArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tpcarArgs2;
			return true;
		}
	}

	public sealed class tpcarnumberArgs
	{
		public static bool TryParse(object[] wire, out tpcarnumberArgs dto, out string error)
		{
			error = null;
			tpcarnumberArgs tpcarnumberArgs2 = new tpcarnumberArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tpcarnumberArgs2;
			return true;
		}
	}

	public sealed class tphouseArgs
	{
		public static bool TryParse(object[] wire, out tphouseArgs dto, out string error)
		{
			error = null;
			tphouseArgs tphouseArgs2 = new tphouseArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tphouseArgs2;
			return true;
		}
	}

	public sealed class tr_ev_startArgs
	{
		public static bool TryParse(object[] wire, out tr_ev_startArgs dto, out string error)
		{
			error = null;
			tr_ev_startArgs tr_ev_startArgs2 = new tr_ev_startArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tr_ev_startArgs2;
			return true;
		}
	}

	public sealed class trace_mainlogsArgs
	{
		public static bool TryParse(object[] wire, out trace_mainlogsArgs dto, out string error)
		{
			error = null;
			trace_mainlogsArgs trace_mainlogsArgs2 = new trace_mainlogsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = trace_mainlogsArgs2;
			return true;
		}
	}

	public sealed class traceCoinsExchange_actionArgs
	{
		public string A0 { get; set; }

		public int A1 { get; set; }

		public string A2 { get; set; }

		public static bool TryParse(object[] wire, out traceCoinsExchange_actionArgs dto, out string error)
		{
			error = null;
			traceCoinsExchange_actionArgs traceCoinsExchange_actionArgs2 = new traceCoinsExchange_actionArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			traceCoinsExchange_actionArgs2.A0 = value;
			if (!TryInt(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			traceCoinsExchange_actionArgs2.A1 = value2;
			traceCoinsExchange_actionArgs2.A2 = ((wire.Length > 2 && wire[2] != null) ? wire[2].ToString() : null);
			dto = traceCoinsExchange_actionArgs2;
			return true;
		}
	}

	public sealed class trainClientInitArgs
	{
		public double A0 { get; set; }

		public static bool TryParse(object[] wire, out trainClientInitArgs dto, out string error)
		{
			error = null;
			trainClientInitArgs trainClientInitArgs2 = new trainClientInitArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryDouble(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			trainClientInitArgs2.A0 = value;
			dto = trainClientInitArgs2;
			return true;
		}
	}

	public sealed class trainNearStateArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out trainNearStateArgs dto, out string error)
		{
			error = null;
			trainNearStateArgs trainNearStateArgs2 = new trainNearStateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			trainNearStateArgs2.A0 = value;
			dto = trainNearStateArgs2;
			return true;
		}
	}

	public sealed class TRUCKER_RENT_PEDArgs
	{
		public static bool TryParse(object[] wire, out TRUCKER_RENT_PEDArgs dto, out string error)
		{
			error = null;
			TRUCKER_RENT_PEDArgs tRUCKER_RENT_PEDArgs = new TRUCKER_RENT_PEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tRUCKER_RENT_PEDArgs;
			return true;
		}
	}

	public sealed class tscArgs
	{
		public static bool TryParse(object[] wire, out tscArgs dto, out string error)
		{
			error = null;
			tscArgs tscArgs2 = new tscArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tscArgs2;
			return true;
		}
	}

	public sealed class turborArgs
	{
		public static bool TryParse(object[] wire, out turborArgs dto, out string error)
		{
			error = null;
			turborArgs turborArgs2 = new turborArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = turborArgs2;
			return true;
		}
	}

	public sealed class tyreBurstMaskArgs
	{
		public static bool TryParse(object[] wire, out tyreBurstMaskArgs dto, out string error)
		{
			error = null;
			tyreBurstMaskArgs tyreBurstMaskArgs2 = new tyreBurstMaskArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = tyreBurstMaskArgs2;
			return true;
		}
	}

	public sealed class unbanArgs
	{
		public static bool TryParse(object[] wire, out unbanArgs dto, out string error)
		{
			error = null;
			unbanArgs unbanArgs2 = new unbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unbanArgs2;
			return true;
		}
	}

	public sealed class unbanipArgs
	{
		public static bool TryParse(object[] wire, out unbanipArgs dto, out string error)
		{
			error = null;
			unbanipArgs unbanipArgs2 = new unbanipArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unbanipArgs2;
			return true;
		}
	}

	public sealed class unbanloginArgs
	{
		public static bool TryParse(object[] wire, out unbanloginArgs dto, out string error)
		{
			error = null;
			unbanloginArgs unbanloginArgs2 = new unbanloginArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unbanloginArgs2;
			return true;
		}
	}

	public sealed class unbanmpArgs
	{
		public static bool TryParse(object[] wire, out unbanmpArgs dto, out string error)
		{
			error = null;
			unbanmpArgs unbanmpArgs2 = new unbanmpArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unbanmpArgs2;
			return true;
		}
	}

	public sealed class uncrimebanArgs
	{
		public static bool TryParse(object[] wire, out uncrimebanArgs dto, out string error)
		{
			error = null;
			uncrimebanArgs uncrimebanArgs2 = new uncrimebanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = uncrimebanArgs2;
			return true;
		}
	}

	public sealed class unfzArgs
	{
		public static bool TryParse(object[] wire, out unfzArgs dto, out string error)
		{
			error = null;
			unfzArgs unfzArgs2 = new unfzArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unfzArgs2;
			return true;
		}
	}

	public sealed class ungunbanArgs
	{
		public static bool TryParse(object[] wire, out ungunbanArgs dto, out string error)
		{
			error = null;
			ungunbanArgs ungunbanArgs2 = new ungunbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = ungunbanArgs2;
			return true;
		}
	}

	public sealed class unhardbanArgs
	{
		public static bool TryParse(object[] wire, out unhardbanArgs dto, out string error)
		{
			error = null;
			unhardbanArgs unhardbanArgs2 = new unhardbanArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unhardbanArgs2;
			return true;
		}
	}

	public sealed class unjailArgs
	{
		public static bool TryParse(object[] wire, out unjailArgs dto, out string error)
		{
			error = null;
			unjailArgs unjailArgs2 = new unjailArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unjailArgs2;
			return true;
		}
	}

	public sealed class unloadiplArgs
	{
		public static bool TryParse(object[] wire, out unloadiplArgs dto, out string error)
		{
			error = null;
			unloadiplArgs unloadiplArgs2 = new unloadiplArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unloadiplArgs2;
			return true;
		}
	}

	public sealed class unloadpropArgs
	{
		public static bool TryParse(object[] wire, out unloadpropArgs dto, out string error)
		{
			error = null;
			unloadpropArgs unloadpropArgs2 = new unloadpropArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unloadpropArgs2;
			return true;
		}
	}

	public sealed class unlockdeviceArgs
	{
		public static bool TryParse(object[] wire, out unlockdeviceArgs dto, out string error)
		{
			error = null;
			unlockdeviceArgs unlockdeviceArgs2 = new unlockdeviceArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unlockdeviceArgs2;
			return true;
		}
	}

	public sealed class unmuteArgs
	{
		public static bool TryParse(object[] wire, out unmuteArgs dto, out string error)
		{
			error = null;
			unmuteArgs unmuteArgs2 = new unmuteArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unmuteArgs2;
			return true;
		}
	}

	public sealed class unmuteAllArgs
	{
		public static bool TryParse(object[] wire, out unmuteAllArgs dto, out string error)
		{
			error = null;
			unmuteAllArgs unmuteAllArgs2 = new unmuteAllArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unmuteAllArgs2;
			return true;
		}
	}

	public sealed class UnSpectateArgs
	{
		public static bool TryParse(object[] wire, out UnSpectateArgs dto, out string error)
		{
			error = null;
			UnSpectateArgs unSpectateArgs = new UnSpectateArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unSpectateArgs;
			return true;
		}
	}

	public sealed class unvanishArgs
	{
		public static bool TryParse(object[] wire, out unvanishArgs dto, out string error)
		{
			error = null;
			unvanishArgs unvanishArgs2 = new unvanishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unvanishArgs2;
			return true;
		}
	}

	public sealed class UnVanishArgs
	{
		public static bool TryParse(object[] wire, out UnVanishArgs dto, out string error)
		{
			error = null;
			UnVanishArgs unVanishArgs = new UnVanishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unVanishArgs;
			return true;
		}
	}

	public sealed class unwarnArgs
	{
		public static bool TryParse(object[] wire, out unwarnArgs dto, out string error)
		{
			error = null;
			unwarnArgs unwarnArgs2 = new unwarnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = unwarnArgs2;
			return true;
		}
	}

	public sealed class updateadminaccessArgs
	{
		public static bool TryParse(object[] wire, out updateadminaccessArgs dto, out string error)
		{
			error = null;
			updateadminaccessArgs updateadminaccessArgs2 = new updateadminaccessArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = updateadminaccessArgs2;
			return true;
		}
	}

	public sealed class updatecdnArgs
	{
		public static bool TryParse(object[] wire, out updatecdnArgs dto, out string error)
		{
			error = null;
			updatecdnArgs updatecdnArgs2 = new updatecdnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = updatecdnArgs2;
			return true;
		}
	}

	public sealed class updateRadioVolumeArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out updateRadioVolumeArgs dto, out string error)
		{
			error = null;
			updateRadioVolumeArgs updateRadioVolumeArgs2 = new updateRadioVolumeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			updateRadioVolumeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = updateRadioVolumeArgs2;
			return true;
		}
	}

	public sealed class updatereport_jsonArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out updatereport_jsonArgs dto, out string error)
		{
			error = null;
			updatereport_jsonArgs updatereport_jsonArgs2 = new updatereport_jsonArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			updatereport_jsonArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = updatereport_jsonArgs2;
			return true;
		}
	}

	public sealed class UpdateServerPlayersInLobbyMenuListArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out UpdateServerPlayersInLobbyMenuListArgs dto, out string error)
		{
			error = null;
			UpdateServerPlayersInLobbyMenuListArgs updateServerPlayersInLobbyMenuListArgs = new UpdateServerPlayersInLobbyMenuListArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			updateServerPlayersInLobbyMenuListArgs.A0 = value;
			dto = updateServerPlayersInLobbyMenuListArgs;
			return true;
		}
	}

	public sealed class UpdateVoiceRadioArgs
	{
		public static bool TryParse(object[] wire, out UpdateVoiceRadioArgs dto, out string error)
		{
			error = null;
			UpdateVoiceRadioArgs updateVoiceRadioArgs = new UpdateVoiceRadioArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = updateVoiceRadioArgs;
			return true;
		}
	}

	public sealed class UpdateWalkieTalkieFrequencyArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out UpdateWalkieTalkieFrequencyArgs dto, out string error)
		{
			error = null;
			UpdateWalkieTalkieFrequencyArgs updateWalkieTalkieFrequencyArgs = new UpdateWalkieTalkieFrequencyArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			updateWalkieTalkieFrequencyArgs.A0 = value;
			dto = updateWalkieTalkieFrequencyArgs;
			return true;
		}
	}

	public sealed class UpdateWalkieTalkieFrequency_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out UpdateWalkieTalkieFrequency_clientArgs dto, out string error)
		{
			error = null;
			UpdateWalkieTalkieFrequency_clientArgs updateWalkieTalkieFrequency_clientArgs = new UpdateWalkieTalkieFrequency_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			updateWalkieTalkieFrequency_clientArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = updateWalkieTalkieFrequency_clientArgs;
			return true;
		}
	}

	public sealed class UpdateWalkieTalkieVolume_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out UpdateWalkieTalkieVolume_clientArgs dto, out string error)
		{
			error = null;
			UpdateWalkieTalkieVolume_clientArgs updateWalkieTalkieVolume_clientArgs = new UpdateWalkieTalkieVolume_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			updateWalkieTalkieVolume_clientArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = updateWalkieTalkieVolume_clientArgs;
			return true;
		}
	}

	public sealed class vanishArgs
	{
		public static bool TryParse(object[] wire, out vanishArgs dto, out string error)
		{
			error = null;
			vanishArgs vanishArgs2 = new vanishArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vanishArgs2;
			return true;
		}
	}

	public sealed class VanishPosArgs
	{
		public float A0 { get; set; }

		public float A1 { get; set; }

		public float A2 { get; set; }

		public static bool TryParse(object[] wire, out VanishPosArgs dto, out string error)
		{
			error = null;
			VanishPosArgs vanishPosArgs = new VanishPosArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryFloat(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			vanishPosArgs.A0 = value;
			if (!TryFloat(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vanishPosArgs.A1 = value2;
			if (!TryFloat(wire, 2, out var value3))
			{
				error = "a2";
				dto = null;
				return false;
			}
			vanishPosArgs.A2 = value3;
			dto = vanishPosArgs;
			return true;
		}
	}

	public sealed class VanishSelectArgs
	{
		public bool A0 { get; set; }

		public static bool TryParse(object[] wire, out VanishSelectArgs dto, out string error)
		{
			error = null;
			VanishSelectArgs vanishSelectArgs = new VanishSelectArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryBool(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			vanishSelectArgs.A0 = value;
			dto = vanishSelectArgs;
			return true;
		}
	}

	public sealed class vehArgs
	{
		public static bool TryParse(object[] wire, out vehArgs dto, out string error)
		{
			error = null;
			vehArgs vehArgs2 = new vehArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehArgs2;
			return true;
		}
	}

	public sealed class veh_custommodel_minArgs
	{
		public static bool TryParse(object[] wire, out veh_custommodel_minArgs dto, out string error)
		{
			error = null;
			veh_custommodel_minArgs veh_custommodel_minArgs2 = new veh_custommodel_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = veh_custommodel_minArgs2;
			return true;
		}
	}

	public sealed class vehchangeArgs
	{
		public static bool TryParse(object[] wire, out vehchangeArgs dto, out string error)
		{
			error = null;
			vehchangeArgs vehchangeArgs2 = new vehchangeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehchangeArgs2;
			return true;
		}
	}

	public sealed class vehcustomArgs
	{
		public static bool TryParse(object[] wire, out vehcustomArgs dto, out string error)
		{
			error = null;
			vehcustomArgs vehcustomArgs2 = new vehcustomArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehcustomArgs2;
			return true;
		}
	}

	public sealed class vehcustompcolorArgs
	{
		public static bool TryParse(object[] wire, out vehcustompcolorArgs dto, out string error)
		{
			error = null;
			vehcustompcolorArgs vehcustompcolorArgs2 = new vehcustompcolorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehcustompcolorArgs2;
			return true;
		}
	}

	public sealed class vehcustomscolorArgs
	{
		public static bool TryParse(object[] wire, out vehcustomscolorArgs dto, out string error)
		{
			error = null;
			vehcustomscolorArgs vehcustomscolorArgs2 = new vehcustomscolorArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehcustomscolorArgs2;
			return true;
		}
	}

	public sealed class vehicleArgs
	{
		public static bool TryParse(object[] wire, out vehicleArgs dto, out string error)
		{
			error = null;
			vehicleArgs vehicleArgs2 = new vehicleArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehicleArgs2;
			return true;
		}
	}

	public sealed class VEHICLE_MARKET_AREA_IDArgs
	{
		public static bool TryParse(object[] wire, out VEHICLE_MARKET_AREA_IDArgs dto, out string error)
		{
			error = null;
			VEHICLE_MARKET_AREA_IDArgs vEHICLE_MARKET_AREA_IDArgs = new VEHICLE_MARKET_AREA_IDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vEHICLE_MARKET_AREA_IDArgs;
			return true;
		}
	}

	public sealed class VEHICLE_MARKET_IS_ENTITYArgs
	{
		public object A0 { get; set; }

		public object A1 { get; set; }

		public static bool TryParse(object[] wire, out VEHICLE_MARKET_IS_ENTITYArgs dto, out string error)
		{
			error = null;
			VEHICLE_MARKET_IS_ENTITYArgs vEHICLE_MARKET_IS_ENTITYArgs = new VEHICLE_MARKET_IS_ENTITYArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vEHICLE_MARKET_IS_ENTITYArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			vEHICLE_MARKET_IS_ENTITYArgs.A1 = ((wire.Length > 1) ? wire[1] : null);
			dto = vEHICLE_MARKET_IS_ENTITYArgs;
			return true;
		}
	}

	public sealed class VEHICLE_MARKET_PLACEArgs
	{
		public static bool TryParse(object[] wire, out VEHICLE_MARKET_PLACEArgs dto, out string error)
		{
			error = null;
			VEHICLE_MARKET_PLACEArgs vEHICLE_MARKET_PLACEArgs = new VEHICLE_MARKET_PLACEArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vEHICLE_MARKET_PLACEArgs;
			return true;
		}
	}

	public sealed class VEHICLE_MARKET_SELECTEDArgs
	{
		public static bool TryParse(object[] wire, out VEHICLE_MARKET_SELECTEDArgs dto, out string error)
		{
			error = null;
			VEHICLE_MARKET_SELECTEDArgs vEHICLE_MARKET_SELECTEDArgs = new VEHICLE_MARKET_SELECTEDArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vEHICLE_MARKET_SELECTEDArgs;
			return true;
		}
	}

	public sealed class vehicleFractionSelectedArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out vehicleFractionSelectedArgs dto, out string error)
		{
			error = null;
			vehicleFractionSelectedArgs vehicleFractionSelectedArgs2 = new vehicleFractionSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehicleFractionSelectedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vehicleFractionSelectedArgs2.A1 = value;
			dto = vehicleFractionSelectedArgs2;
			return true;
		}
	}

	public sealed class vehicleSelectedArgs
	{
		public object A0 { get; set; }

		public int A1 { get; set; }

		public static bool TryParse(object[] wire, out vehicleSelectedArgs dto, out string error)
		{
			error = null;
			vehicleSelectedArgs vehicleSelectedArgs2 = new vehicleSelectedArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehicleSelectedArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryInt(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vehicleSelectedArgs2.A1 = value;
			dto = vehicleSelectedArgs2;
			return true;
		}
	}

	public sealed class vehicleStreamInArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out vehicleStreamInArgs dto, out string error)
		{
			error = null;
			vehicleStreamInArgs vehicleStreamInArgs2 = new vehicleStreamInArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehicleStreamInArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = vehicleStreamInArgs2;
			return true;
		}
	}

	public sealed class vehicleStreamOutArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out vehicleStreamOutArgs dto, out string error)
		{
			error = null;
			vehicleStreamOutArgs vehicleStreamOutArgs2 = new vehicleStreamOutArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehicleStreamOutArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = vehicleStreamOutArgs2;
			return true;
		}
	}

	public sealed class vehsArgs
	{
		public static bool TryParse(object[] wire, out vehsArgs dto, out string error)
		{
			error = null;
			vehsArgs vehsArgs2 = new vehsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vehsArgs2;
			return true;
		}
	}

	public sealed class VehStream_GetVehicleDirtLevelArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out VehStream_GetVehicleDirtLevelArgs dto, out string error)
		{
			error = null;
			VehStream_GetVehicleDirtLevelArgs vehStream_GetVehicleDirtLevelArgs = new VehStream_GetVehicleDirtLevelArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehStream_GetVehicleDirtLevelArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = vehStream_GetVehicleDirtLevelArgs;
			return true;
		}
	}

	public sealed class VehStream_RadioChangeArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out VehStream_RadioChangeArgs dto, out string error)
		{
			error = null;
			VehStream_RadioChangeArgs vehStream_RadioChangeArgs = new VehStream_RadioChangeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			vehStream_RadioChangeArgs.A0 = value;
			dto = vehStream_RadioChangeArgs;
			return true;
		}
	}

	public sealed class VehStream_SetIndicatorLightsDataArgs
	{
		public object A0 { get; set; }

		public bool A1 { get; set; }

		public bool A2 { get; set; }

		public static bool TryParse(object[] wire, out VehStream_SetIndicatorLightsDataArgs dto, out string error)
		{
			error = null;
			VehStream_SetIndicatorLightsDataArgs vehStream_SetIndicatorLightsDataArgs = new VehStream_SetIndicatorLightsDataArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 3)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehStream_SetIndicatorLightsDataArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryBool(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vehStream_SetIndicatorLightsDataArgs.A1 = value;
			if (!TryBool(wire, 2, out var value2))
			{
				error = "a2";
				dto = null;
				return false;
			}
			vehStream_SetIndicatorLightsDataArgs.A2 = value2;
			dto = vehStream_SetIndicatorLightsDataArgs;
			return true;
		}
	}

	public sealed class VehStream_SetVehicleDirtArgs
	{
		public object A0 { get; set; }

		public float A1 { get; set; }

		public static bool TryParse(object[] wire, out VehStream_SetVehicleDirtArgs dto, out string error)
		{
			error = null;
			VehStream_SetVehicleDirtArgs vehStream_SetVehicleDirtArgs = new VehStream_SetVehicleDirtArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehStream_SetVehicleDirtArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryFloat(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vehStream_SetVehicleDirtArgs.A1 = value;
			dto = vehStream_SetVehicleDirtArgs;
			return true;
		}
	}

	public sealed class VehStream_updateSirenStatusArgs
	{
		public object A0 { get; set; }

		public bool A1 { get; set; }

		public static bool TryParse(object[] wire, out VehStream_updateSirenStatusArgs dto, out string error)
		{
			error = null;
			VehStream_updateSirenStatusArgs vehStream_updateSirenStatusArgs = new VehStream_updateSirenStatusArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			vehStream_updateSirenStatusArgs.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryBool(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			vehStream_updateSirenStatusArgs.A1 = value;
			dto = vehStream_updateSirenStatusArgs;
			return true;
		}
	}

	public sealed class viewBadgeArgs
	{
		public object A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out viewBadgeArgs dto, out string error)
		{
			error = null;
			viewBadgeArgs viewBadgeArgs2 = new viewBadgeArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			viewBadgeArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			if (!TryString(wire, 1, out var value))
			{
				error = "a1";
				dto = null;
				return false;
			}
			viewBadgeArgs2.A1 = value;
			dto = viewBadgeArgs2;
			return true;
		}
	}

	public sealed class vlistArgs
	{
		public static bool TryParse(object[] wire, out vlistArgs dto, out string error)
		{
			error = null;
			vlistArgs vlistArgs2 = new vlistArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = vlistArgs2;
			return true;
		}
	}

	public sealed class voice_diffArgs
	{
		public string A0 { get; set; }

		public string A1 { get; set; }

		public static bool TryParse(object[] wire, out voice_diffArgs dto, out string error)
		{
			error = null;
			voice_diffArgs voice_diffArgs2 = new voice_diffArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 2)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryString(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			voice_diffArgs2.A0 = value;
			if (!TryString(wire, 1, out var value2))
			{
				error = "a1";
				dto = null;
				return false;
			}
			voice_diffArgs2.A1 = value2;
			dto = voice_diffArgs2;
			return true;
		}
	}

	public sealed class voice_resetListenersArgs
	{
		public static bool TryParse(object[] wire, out voice_resetListenersArgs dto, out string error)
		{
			error = null;
			voice_resetListenersArgs voice_resetListenersArgs2 = new voice_resetListenersArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = voice_resetListenersArgs2;
			return true;
		}
	}

	public sealed class voicezoneArgs
	{
		public static bool TryParse(object[] wire, out voicezoneArgs dto, out string error)
		{
			error = null;
			voicezoneArgs voicezoneArgs2 = new voicezoneArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = voicezoneArgs2;
			return true;
		}
	}

	public sealed class voteMafiaGameArgs
	{
		public int A0 { get; set; }

		public static bool TryParse(object[] wire, out voteMafiaGameArgs dto, out string error)
		{
			error = null;
			voteMafiaGameArgs voteMafiaGameArgs2 = new voteMafiaGameArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 1)
			{
				error = "arity";
				dto = null;
				return false;
			}
			if (!TryInt(wire, 0, out var value))
			{
				error = "a0";
				dto = null;
				return false;
			}
			voteMafiaGameArgs2.A0 = value;
			dto = voteMafiaGameArgs2;
			return true;
		}
	}

	public sealed class voteMafiaGame_clientArgs
	{
		public object A0 { get; set; }

		public static bool TryParse(object[] wire, out voteMafiaGame_clientArgs dto, out string error)
		{
			error = null;
			voteMafiaGame_clientArgs voteMafiaGame_clientArgs2 = new voteMafiaGame_clientArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			voteMafiaGame_clientArgs2.A0 = ((wire.Length != 0) ? wire[0] : null);
			dto = voteMafiaGame_clientArgs2;
			return true;
		}
	}

	public sealed class warnArgs
	{
		public static bool TryParse(object[] wire, out warnArgs dto, out string error)
		{
			error = null;
			warnArgs warnArgs2 = new warnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = warnArgs2;
			return true;
		}
	}

	public sealed class weapon_attachmentsArgs
	{
		public static bool TryParse(object[] wire, out weapon_attachmentsArgs dto, out string error)
		{
			error = null;
			weapon_attachmentsArgs weapon_attachmentsArgs2 = new weapon_attachmentsArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = weapon_attachmentsArgs2;
			return true;
		}
	}

	public sealed class weapon_stripHolsterArgs
	{
		public static bool TryParse(object[] wire, out weapon_stripHolsterArgs dto, out string error)
		{
			error = null;
			weapon_stripHolsterArgs weapon_stripHolsterArgs2 = new weapon_stripHolsterArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = weapon_stripHolsterArgs2;
			return true;
		}
	}

	public sealed class weatherinfoArgs
	{
		public static bool TryParse(object[] wire, out weatherinfoArgs dto, out string error)
		{
			error = null;
			weatherinfoArgs weatherinfoArgs2 = new weatherinfoArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = weatherinfoArgs2;
			return true;
		}
	}

	public sealed class winlogArgs
	{
		public static bool TryParse(object[] wire, out winlogArgs dto, out string error)
		{
			error = null;
			winlogArgs winlogArgs2 = new winlogArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = winlogArgs2;
			return true;
		}
	}

	public sealed class winlog_receive_minArgs
	{
		public static bool TryParse(object[] wire, out winlog_receive_minArgs dto, out string error)
		{
			error = null;
			winlog_receive_minArgs winlog_receive_minArgs2 = new winlog_receive_minArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = winlog_receive_minArgs2;
			return true;
		}
	}

	public sealed class xmasspawnArgs
	{
		public static bool TryParse(object[] wire, out xmasspawnArgs dto, out string error)
		{
			error = null;
			xmasspawnArgs xmasspawnArgs2 = new xmasspawnArgs();
			if (wire == null)
			{
				wire = Array.Empty<object>();
			}
			if (wire.Length < 0)
			{
				error = "arity";
				dto = null;
				return false;
			}
			dto = xmasspawnArgs2;
			return true;
		}
	}

	private static bool TryInt(object[] wire, int i, out int value)
	{
		value = 0;
		if (i >= wire.Length || wire[i] == null)
		{
			return true;
		}
		return WireNumbers.TryInt(wire[i], out value);
	}

	private static bool TryLong(object[] wire, int i, out long value)
	{
		value = 0L;
		if (i >= wire.Length || wire[i] == null)
		{
			return true;
		}
		return WireNumbers.TryLong(wire[i], out value);
	}

	private static bool TryFloat(object[] wire, int i, out float value)
	{
		value = 0f;
		if (i >= wire.Length || wire[i] == null)
		{
			return true;
		}
		return WireNumbers.TryFloat(wire[i], out value);
	}

	private static bool TryDouble(object[] wire, int i, out double value)
	{
		value = 0.0;
		if (i >= wire.Length || wire[i] == null)
		{
			return true;
		}
		return WireNumbers.TryDouble(wire[i], out value);
	}

	private static bool TryBool(object[] wire, int i, out bool value)
	{
		value = false;
		if (i >= wire.Length || wire[i] == null)
		{
			return true;
		}
		if (wire[i] is bool flag)
		{
			value = flag;
			return true;
		}
		if (wire[i] is int num)
		{
			value = num != 0;
			return true;
		}
		return bool.TryParse(wire[i].ToString(), out value);
	}

	private static bool TryString(object[] wire, int i, out string value)
	{
		value = null;
		if (i >= wire.Length || wire[i] == null)
		{
			return false;
		}
		value = wire[i].ToString();
		return true;
	}
}
