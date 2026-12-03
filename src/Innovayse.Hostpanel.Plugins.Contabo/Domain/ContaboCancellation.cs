namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// The answer of a cancellation: the day Contabo ends the contract and removes the instance.
/// </summary>
/// <param name="CancelDate">The day the contract ends.</param>
public sealed record ContaboCancellation(DateOnly CancelDate);
