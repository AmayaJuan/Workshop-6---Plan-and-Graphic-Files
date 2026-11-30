namespace Backend;

/// <summary> A directed edge pointing to a vertex, with its weight (meters). </summary>
public readonly record struct Edge<T>(T To, double Weight);