using System.Collections.Generic;

namespace NeptuneEvo.Core;

public class PlayerCustomization
{
	public int Gender { get; set; }

	public ParentData? Parents { get; set; }

	public float[] Features { get; set; } = new float[20];

	public AppearanceItem[] Appearance { get; set; } = new AppearanceItem[10];

	public HairData? Hair { get; set; }

	public int EyeColor { get; set; }

	public Dictionary<int, List<Tattoo>> Tattoos { get; set; } = new Dictionary<int, List<Tattoo>>
	{
		{
			0,
			new List<Tattoo>()
		},
		{
			1,
			new List<Tattoo>()
		},
		{
			2,
			new List<Tattoo>()
		},
		{
			3,
			new List<Tattoo>()
		},
		{
			4,
			new List<Tattoo>()
		},
		{
			5,
			new List<Tattoo>()
		}
	};

	public PlayerCustomization()
	{
		Gender = 0;
		Parents = new ParentData(0, 0, 1f, 1f);
		for (int i = 0; i < Features.Length; i++)
		{
			Features[i] = 0f;
		}
		for (int j = 0; j < Appearance.Length; j++)
		{
			Appearance[j] = new AppearanceItem(255, 1f, 0);
		}
		Hair = new HairData(0, 0, 0);
	}
}
