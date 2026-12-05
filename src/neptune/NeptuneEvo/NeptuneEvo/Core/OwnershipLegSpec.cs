namespace NeptuneEvo.Core;

public readonly struct OwnershipLegSpec(string operationKey, OwnershipAssetKind propertyType, int propertyId, int fromOwner, int toOwner, string? creditKey = null, string? debitKey = null)
{
	public readonly OwnershipAssetKind PropertyType = propertyType;

	public readonly int PropertyId = propertyId;

	public readonly int FromOwner = fromOwner;

	public readonly int ToOwner = toOwner;

	public readonly string OperationKey = operationKey;

	public readonly string? CreditKey = creditKey;

	public readonly string? DebitKey = debitKey;
}
