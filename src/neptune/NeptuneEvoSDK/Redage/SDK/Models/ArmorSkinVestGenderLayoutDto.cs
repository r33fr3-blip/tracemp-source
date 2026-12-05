using System.Collections.Generic;

namespace Redage.SDK.Models;

public class ArmorSkinVestGenderLayoutDto
{
	public ArmorSkinVestCivilianDto? Civilian { get; set; }

	public Dictionary<string, ArmorSkinVestPair> ServiceLight { get; set; } = new Dictionary<string, ArmorSkinVestPair>();

	public Dictionary<string, ArmorSkinVestPair> ServiceHeavy { get; set; } = new Dictionary<string, ArmorSkinVestPair>();

	public List<ArmorSkinVestCardDto> Cards { get; set; } = new List<ArmorSkinVestCardDto>();
}
