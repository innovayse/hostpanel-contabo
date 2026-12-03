using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Contabo.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Contabo.Tests.Domain;

/// <summary>
/// The classification of an error answer from its HTTP status and the status its body repeats.
/// </summary>
public sealed class ContaboErrorsTests
{
    /// <summary>
    /// The documented refusals are recognised when the body repeats the status.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="expected">The failure expected.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, ContaboFailure.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized, ContaboFailure.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, ContaboFailure.AccessDenied)]
    [InlineData(HttpStatusCode.PaymentRequired, ContaboFailure.PaymentRequired)]
    [InlineData(HttpStatusCode.BadRequest, ContaboFailure.Rejected)]
    public void Classify_RepeatedStatus_IsARefusal(HttpStatusCode status, ContaboFailure expected)
    {
        Assert.Equal(expected, ContaboErrors.Classify(status, (int)status));
    }

    /// <summary>
    /// A body that does not repeat the status (a proxy's), a conflict, a rate limit and a server error are not refusals.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="bodyStatus">The status the body repeats.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, null)]
    [InlineData(HttpStatusCode.NotFound, 500)]
    [InlineData(HttpStatusCode.Conflict, 409)]
    [InlineData(HttpStatusCode.TooManyRequests, 429)]
    [InlineData(HttpStatusCode.InternalServerError, 500)]
    public void Classify_OtherAnswers_AreNotRefusals(HttpStatusCode status, int? bodyStatus)
    {
        Assert.Null(ContaboErrors.Classify(status, bodyStatus));
    }

    /// <summary>
    /// The kinds of an unknown outcome follow the status.
    /// </summary>
    [Fact]
    public void KindOf_Statuses_MapToKinds()
    {
        Assert.Equal(ContaboApiFailureKind.RateLimited, ContaboErrors.KindOf(HttpStatusCode.TooManyRequests));
        Assert.Equal(ContaboApiFailureKind.ServerError, ContaboErrors.KindOf(HttpStatusCode.BadGateway));
        Assert.Equal(ContaboApiFailureKind.Unexpected, ContaboErrors.KindOf(HttpStatusCode.Conflict));
    }

    /// <summary>
    /// A refusal maps to the host's reason, and a missing resource where a refusal was expected is thrown.
    /// </summary>
    [Fact]
    public void ToRefusal_Failures_MapOrThrow()
    {
        Assert.Equal(PanelRefusalReason.AccessDenied, ContaboErrors.ToRefusal(ContaboFailure.AccessDenied));
        Assert.Equal(PanelRefusalReason.Other, ContaboErrors.ToRefusal(ContaboFailure.PaymentRequired));
        Assert.Throws<ContaboApiException>(() => ContaboErrors.ToRefusal(ContaboFailure.NotFound));
    }
}
