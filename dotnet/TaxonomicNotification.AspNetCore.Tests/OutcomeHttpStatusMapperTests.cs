using Microsoft.AspNetCore.Http;
using Xunit;

namespace TaxonomicNotification.AspNetCore.Tests;

public class OutcomeHttpStatusMapperTests
{
    public static IEnumerable<object[]> BuiltInMappingCases()
    {
        yield return [TaxonomicClassification.RecordNotFound.TaxonomyPath, StatusCodes.Status404NotFound];
        yield return [TaxonomicClassification.ConcurrencyError.TaxonomyPath, StatusCodes.Status409Conflict];
        yield return [TaxonomicClassification.UpdateAttemptWithOutdatedDataVersionError.TaxonomyPath, StatusCodes.Status409Conflict];
        yield return [TaxonomicClassification.Unauthorized.TaxonomyPath, StatusCodes.Status401Unauthorized];
        yield return [TaxonomicClassification.Forbidden.TaxonomyPath, StatusCodes.Status403Forbidden];
        yield return [TaxonomicClassification.TimeoutError.TaxonomyPath, StatusCodes.Status504GatewayTimeout];
        yield return [TaxonomicClassification.UnexpectedError.TaxonomyPath, StatusCodes.Status500InternalServerError];
        yield return [TaxonomicClassification.Success.TaxonomyPath, StatusCodes.Status200OK];
        yield return [TaxonomicClassification.Warning.TaxonomyPath, StatusCodes.Status200OK];
        yield return [TaxonomicClassification.ValidationError.TaxonomyPath, StatusCodes.Status422UnprocessableEntity];
        yield return [TaxonomicClassification.Error.TaxonomyPath, StatusCodes.Status422UnprocessableEntity];
    }

    [Theory]
    [MemberData(nameof(BuiltInMappingCases))]
    public void MapStatusCode_UsesUnifiedBuiltInTaxonomyRules(string taxonomyPath, int expectedStatus)
    {
        var actual = OutcomeHttpStatusMapper.MapStatusCode(taxonomyPath);
        Assert.Equal(expectedStatus, actual);
    }

    [Fact]
    public void MapStatusCode_CustomRulesOverrideBuiltIn_AndMostSpecificWins()
    {
        var rateLimit = new TaxonomyItem("rate-limit", TaxonomicClassification.Error);
        var burstRateLimit = new TaxonomyItem("burst", rateLimit);

        // Register more specific first, then parent, to verify order independence
        var options = new OutcomeHttpOptions()
            .Map(burstRateLimit, StatusCodes.Status503ServiceUnavailable)
            .Map(rateLimit, StatusCodes.Status429TooManyRequests)
            .Map(TaxonomicClassification.TimeoutError, StatusCodes.Status408RequestTimeout);

        Assert.Equal(StatusCodes.Status429TooManyRequests, OutcomeHttpStatusMapper.MapStatusCode(rateLimit.TaxonomyPath, options));
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, OutcomeHttpStatusMapper.MapStatusCode(burstRateLimit.TaxonomyPath, options));
        Assert.Equal(StatusCodes.Status408RequestTimeout, OutcomeHttpStatusMapper.MapStatusCode(TaxonomicClassification.TimeoutError.TaxonomyPath, options));
    }
}
