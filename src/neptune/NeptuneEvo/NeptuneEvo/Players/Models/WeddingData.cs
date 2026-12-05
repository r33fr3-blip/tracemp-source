using NeptuneEvo.Chars;
using NeptuneEvo.Handles;

namespace NeptuneEvo.Players.Models;

public class WeddingData
{
	internal readonly StorefrontPurchases.Buyer Actor;

	internal readonly StorefrontPurchases.Buyer? Peer;

	internal readonly int ActorUuid;

	internal readonly int PeerUuid;

	internal readonly string ActorName;

	internal readonly string PeerName;

	internal readonly int ActorWeddingUuid;

	internal readonly int PeerWeddingUuid;

	public ExtPlayer? player { get; set; }

	public int type { get; }

	public int typeSurname { get; }

	public WeddingData(ExtPlayer issuer, ExtPlayer? target, int kind, int surname)
	{
		Actor = new StorefrontPurchases.Buyer(issuer);
		Peer = ((target == null) ? null : new StorefrontPurchases.Buyer(target));
		player = target;
		type = kind;
		typeSurname = surname;
		ActorUuid = Actor.Character.UUID;
		ActorName = Actor.Character.FirstName + "_" + Actor.Character.LastName;
		ActorWeddingUuid = Actor.Character.WeddingUUID;
		PeerUuid = ((kind == 0) ? (Peer?.Character?.UUID).GetValueOrDefault() : ActorWeddingUuid);
		PeerName = ((Peer?.Character == null) ? Actor.Character.WeddingName : (Peer.Character.FirstName + "_" + Peer.Character.LastName));
		PeerWeddingUuid = Peer?.Character?.WeddingUUID ?? ActorUuid;
	}

	internal bool IsCurrent(bool requirePeer)
	{
		if (!Actor.IsCurrent() || Actor.Character.UUID != ActorUuid || Actor.Character.WeddingUUID != ActorWeddingUuid || Actor.Character.FirstName + "_" + Actor.Character.LastName != ActorName)
		{
			return false;
		}
		if (!requirePeer)
		{
			return true;
		}
		StorefrontPurchases.Buyer? peer = Peer;
		if (peer != null && peer.IsCurrent() && Peer.Character.UUID == PeerUuid && Peer.Character.WeddingUUID == PeerWeddingUuid)
		{
			return Peer.Character.FirstName + "_" + Peer.Character.LastName == PeerName;
		}
		return false;
	}
}
