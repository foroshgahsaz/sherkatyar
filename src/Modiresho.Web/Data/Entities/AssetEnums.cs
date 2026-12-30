namespace Modiresho.Web.Data.Entities;

public enum DepreciationMethod
{
    None = 0,
    StraightLine = 1,
}

public enum AssetMovementType
{
    Assign = 0,
    Transfer = 1,
    Return = 2,
    Loan = 3,
}

public enum AssetDocumentKind
{
    Invoice = 0,
    Warranty = 1,
    Insurance = 2,
    Other = 3,
}