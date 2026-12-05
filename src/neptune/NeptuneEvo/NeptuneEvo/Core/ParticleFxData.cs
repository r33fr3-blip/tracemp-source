namespace NeptuneEvo.Core;

internal class ParticleFxData
{
	public float scale { get; set; } = 1f;

	public ParticleFxColor rgb { get; set; } = new ParticleFxColor();

	public float xOffset { get; set; }

	public float yOffset { get; set; }

	public float zOffset { get; set; }

	public float xRot { get; set; }

	public float yRot { get; set; }

	public float zRot { get; set; }

	public ParticleFxData(float scale = 1f, float xOffset = 0f, float yOffset = 0f, float zOffset = 0f, float xRot = 0f, float yRot = 0f, float zRot = 0f)
	{
		this.scale = scale;
		this.xOffset = xOffset;
		this.yOffset = yOffset;
		this.zOffset = zOffset;
		this.xRot = xRot;
		this.yRot = yRot;
		this.zRot = zRot;
	}
}
