namespace Gooey.Ai;

/// <summary>The normalized reason a provider call failed, the same for every provider.</summary>
public enum AiErrorKind
{
    /// <summary>The failure fits no other kind.</summary>
    Unknown,

    /// <summary>The key is missing, wrong or not allowed to do this.</summary>
    Authentication,

    /// <summary>The provider asked the caller to slow down. <see cref="AiError.RetryAfter"/> may say how long.</summary>
    RateLimited,

    /// <summary>The account has no credit or quota left.</summary>
    QuotaExceeded,

    /// <summary>The request holds more tokens than the model accepts.</summary>
    ContextTooLong,

    /// <summary>The provider refused the request or the response because of its content.</summary>
    ContentBlocked,

    /// <summary>The provider or the model is down, overloaded or unreachable.</summary>
    ProviderUnavailable,

    /// <summary>The provider did not answer in time.</summary>
    Timeout,

    /// <summary>The request is malformed or asks for something the model cannot do.</summary>
    InvalidRequest,

    /// <summary>The caller cancelled the request.</summary>
    Cancelled,

    /// <summary>The provider answered, but the answer is not what the request asked for, for example output that does not match the requested JSON Schema.</summary>
    InvalidResponse,
}
