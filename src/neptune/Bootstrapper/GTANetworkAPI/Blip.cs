namespace GTANetworkAPI;

public class Blip : Entity
{
	public override Vector3 Position
	{
		get
		{
			return base.Position;
		}
		set
		{
			NAPI.Blip.SetBlipPosition(Handle, value);
		}
	}

	public int Color
	{
		get
		{
			return NAPI.Blip.GetBlipColor(Handle);
		}
		set
		{
			NAPI.Blip.SetBlipColor(Handle, value);
		}
	}

	public string Name
	{
		get
		{
			return NAPI.Blip.GetBlipName(this);
		}
		set
		{
			NAPI.Blip.SetBlipName(this, value);
		}
	}

	public override int Transparency
	{
		get
		{
			return base.Transparency;
		}
		set
		{
			NAPI.Blip.SetBlipTransparency(this, value);
		}
	}

	public bool ShortRange
	{
		get
		{
			return NAPI.Blip.GetBlipShortRange(this);
		}
		set
		{
			NAPI.Blip.SetBlipShortRange(this, value);
		}
	}

	public uint Sprite
	{
		get
		{
			return NAPI.Blip.GetBlipSprite(this);
		}
		set
		{
			NAPI.Blip.SetBlipSprite(this, value);
		}
	}

	public float Scale
	{
		get
		{
			return NAPI.Blip.GetBlipScale(this);
		}
		set
		{
			NAPI.Blip.SetBlipScale(this, value);
		}
	}

	public bool RouteVisible
	{
		get
		{
			return NAPI.Blip.GetBlipRouteVisible(this);
		}
		set
		{
			NAPI.Blip.SetBlipRouteVisible(this, value);
		}
	}

	public int RouteColor
	{
		get
		{
			return NAPI.Blip.GetBlipRouteColor(this);
		}
		set
		{
			NAPI.Blip.SetBlipRouteColor(this, value);
		}
	}

	public Blip(NetHandle handle)
		: base(handle)
	{
	}
}
