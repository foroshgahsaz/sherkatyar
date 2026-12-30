namespace Modiresho.Web.Data.Entities;

public sealed class PettyCashFund
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int? CustodianEmployeeId { get; set; }

    public Employee? Custodian { get; set; }

    public decimal CeilingAmount { get; set; }

    public decimal BalanceAmount { get; set; }
}