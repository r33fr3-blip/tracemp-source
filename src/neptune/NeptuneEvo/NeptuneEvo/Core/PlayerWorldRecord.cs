namespace NeptuneEvo.Core;

public sealed class PlayerWorldRecord
{
	public int PlayerId;

	public uint Uuid;

	public float X;

	public float Y;

	public float Z;

	public float Heading;

	public ushort Dim;

	public ushort Dyn;

	public ushort VehId;

	public ushort Ping;

	public byte Health;

	public byte Armor;

	public byte Fps;

	public byte PacketLoss;

	public bool LoggedIn;

	public bool IsAlive;

	public int OrganizationId;

	public int AdminLvl;

	public long UpdatedAtTick;
}
