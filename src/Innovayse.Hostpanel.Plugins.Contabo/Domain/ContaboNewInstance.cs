namespace Innovayse.Hostpanel.Plugins.Contabo.Domain;

/// <summary>
/// An instance to order.
/// </summary>
/// <param name="Installation">What to install on it.</param>
/// <param name="ProductId">The product id, one of <see cref="ContaboPlans.All"/>.</param>
/// <param name="Region">The region, one of <see cref="ContaboRegions.All"/>.</param>
/// <param name="PeriodMonths">The initial contract period in months.</param>
/// <param name="DisplayName">The display name, the name the host chose.</param>
public sealed record ContaboNewInstance(
    ContaboInstallation Installation,
    string ProductId,
    string Region,
    int PeriodMonths,
    string DisplayName);
