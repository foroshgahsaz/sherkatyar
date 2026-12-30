using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class AssetDomainService(ModireshoDbContext db)
{
    public decimal CalculateBookValue(AssetItem asset)
    {
        if (asset.PurchasePrice is null or <= 0)
        {
            return 0;
        }

        if (asset.DepreciationMethod == DepreciationMethod.None)
        {
            return asset.PurchasePrice.Value;
        }

        var rate = asset.AnnualDepreciationRatePercent / 100m;
        return Math.Max(0, asset.PurchasePrice.Value * (1 - rate));
    }

    public async Task RefreshBookValuesAsync(CancellationToken cancellationToken = default)
    {
        var assets = await db.Assets.ToListAsync(cancellationToken);
        foreach (var asset in assets)
        {
            asset.BookValue = CalculateBookValue(asset);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordMovementAsync(
        int assetId,
        AssetMovementType type,
        int? toEmployeeId,
        string? toLocation,
        string dateShamsi,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        var asset = await db.Assets.FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken)
            ?? throw new InvalidOperationException("اموال یافت نشد.");

        var movement = new AssetMovement
        {
            AssetId = assetId,
            MovementType = type,
            FromEmployeeId = asset.AssignedEmployeeId,
            ToEmployeeId = toEmployeeId,
            FromLocation = asset.Location,
            ToLocation = toLocation,
            DateShamsi = dateShamsi,
            Notes = notes,
        };

        asset.AssignedEmployeeId = toEmployeeId;
        if (!string.IsNullOrWhiteSpace(toLocation))
        {
            asset.Location = toLocation;
        }

        asset.Status = type switch
        {
            AssetMovementType.Loan => AssetStatus.AssignedOnLoan,
            AssetMovementType.Return => AssetStatus.Active,
            _ => asset.Status,
        };

        db.AssetMovements.Add(movement);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> StartInventorySessionAsync(string title, string startDateShamsi, CancellationToken cancellationToken = default)
    {
        var assets = await db.Assets.AsNoTracking().ToListAsync(cancellationToken);
        var session = new AssetInventorySession
        {
            Title = title,
            StartDateShamsi = startDateShamsi,
            Lines = assets.Select(a => new AssetInventoryLine
            {
                AssetId = a.Id,
                ScannedCode = a.AssetCode,
                IsFound = false,
            }).ToList(),
        };

        db.AssetInventorySessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public async Task ScanInventoryAsync(int sessionId, string code, bool found, CancellationToken cancellationToken = default)
    {
        var line = await db.AssetInventoryLines
            .FirstOrDefaultAsync(l => l.SessionId == sessionId && l.ScannedCode == code, cancellationToken);

        if (line is null)
        {
            db.AssetInventoryLines.Add(new AssetInventoryLine
            {
                SessionId = sessionId,
                ScannedCode = code,
                IsFound = found,
                HasDiscrepancy = true,
                Notes = "کد خارج از لیست",
            });
        }
        else
        {
            line.IsFound = found;
            line.HasDiscrepancy = !found;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}