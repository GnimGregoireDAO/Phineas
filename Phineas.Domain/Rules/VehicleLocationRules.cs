namespace Phineas.Domain.Rules;

/// <summary>
/// Builds the human-readable spot label printed on the QR label and accepted by the
/// manual scan: site code, aisle, row and position (« MTL-B03-12 »).
/// </summary>
public static class VehicleLocationRules
{
    public const int MaximumAisleLength = 8;
    public const int MinimumCoordinate = 1;
    public const int MaximumCoordinate = 99;

    /// <summary>
    /// Returns the call number for a fully described spot.
    /// Throws <see cref="ArgumentException"/> when a part is missing or out of range,
    /// so a partial spot can never produce a misleading label.
    /// </summary>
    public static string BuildCallNumber(
        string siteCode,
        Enums.ParkingZone zone,
        string aisle,
        int row,
        int position)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(siteCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(aisle);

        if (aisle.Length > MaximumAisleLength)
        {
            throw new ArgumentException(
                $"An aisle cannot exceed {MaximumAisleLength} characters.",
                nameof(aisle));
        }

        if (!IsCoordinateInRange(row))
        {
            throw new ArgumentException(
                $"A row must be between {MinimumCoordinate} and {MaximumCoordinate}.",
                nameof(row));
        }

        if (!IsCoordinateInRange(position))
        {
            throw new ArgumentException(
                $"A position must be between {MinimumCoordinate} and {MaximumCoordinate}.",
                nameof(position));
        }

        var normalizedAisle = aisle.Trim().ToUpperInvariant();

        // The zone is part of the label: two zones can reuse the same aisle/row/
        // position, and the call number must stay unambiguous for manual scanning.
        return $"{siteCode.Trim().ToUpperInvariant()}-{ZoneCodes.For(zone)}-{normalizedAisle}{row:D2}-{position:D2}";
    }

    /// <summary>A coordinate is usable only when it is inside the printable range.</summary>
    public static bool IsCoordinateInRange(int value) =>
        value >= MinimumCoordinate && value <= MaximumCoordinate;
}

/// <summary>Short zone tag used inside call numbers.</summary>
public static class ZoneCodes
{
    public static string For(Enums.ParkingZone zone) => zone switch
    {
        Enums.ParkingZone.Showroom => "SH",
        Enums.ParkingZone.FrontLot => "FL",
        Enums.ParkingZone.BackLot => "BL",
        Enums.ParkingZone.Workshop => "WS",
        Enums.ParkingZone.Wash => "WA",
        Enums.ParkingZone.Delivery => "DL",
        Enums.ParkingZone.Customer => "CU",
        _ => throw new ArgumentOutOfRangeException(nameof(zone), zone, "Unknown parking zone.")
    };
}
