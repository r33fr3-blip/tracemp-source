using System;
using GTANetworkAPI;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Events.HeliCrash.Models;

public class HeliBox
{
	public ExtObject? Obj;

	public ExtColShape? Shape;

	public int Health = 30000;

	public TextLabel? Label;

	public DateTime HackStarted;

	public long Generation;

	public int StartHealth;

	public int StartArmor;

	public DateTime StartCombatAt;

	public int DeathEpoch;

	public bool Committing;

	public bool Ready;

	public ExtPlayer? IsHack;
}
