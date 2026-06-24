using Microsoft.AspNetCore.Http;

namespace WagerLedger.Api;

/// <summary>
/// The consistent API envelope: success is <c>{ ok: true, data }</c>, failure is
/// <c>{ ok: false, error: { code, message } }</c>. Clients check <c>ok</c> before
/// reading <c>data</c>.
/// </summary>
public static class ApiResults
{
    public static IResult Ok(object data) =>
        Results.Json(new { ok = true, data });

    public static IResult Error(int statusCode, string code, string message) =>
        Results.Json(new { ok = false, error = new { code, message } }, statusCode: statusCode);
}
