namespace Backend;

public enum StopKind { Pickup, Delivery }

/// <summary>A single task of the route: a place, an action and the package involved.</summary>
public readonly record struct Stop(string Location, StopKind Kind, int PackageId);