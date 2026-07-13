namespace WcfPerformanceLab.Metrics;

/// <summary>
/// Represents the outcome and duration of one request attempt recorded during
/// the measured phase of a benchmark run.
/// </summary>
public sealed record RequestTiming
{
    private RequestTiming(
        DateTimeOffset startedAt,
        TimeSpan elapsed,
        bool isSuccessful,
        bool isFailed,
        bool isTimedOut,
        string? errorType,
        string? errorMessage)
    {
        StartedAt = startedAt;
        Elapsed = elapsed;
        IsSuccessful = isSuccessful;
        IsFailed = isFailed;
        IsTimedOut = isTimedOut;
        ErrorType = errorType;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    /// Gets the UTC date and time at which the request attempt started.
    /// </summary>
    public DateTimeOffset StartedAt { get; }

    /// <summary>
    /// Gets the amount of time taken by the request attempt.
    /// </summary>
    public TimeSpan Elapsed { get; }

    /// <summary>
    /// Gets a value indicating whether the request completed successfully.
    /// </summary>
    public bool IsSuccessful { get; }

    /// <summary>
    /// Gets a value indicating whether the request failed with an exception
    /// other than a timeout.
    /// </summary>
    public bool IsFailed { get; }

    /// <summary>
    /// Gets a value indicating whether the request failed because its configured
    /// timeout expired.
    /// </summary>
    public bool IsTimedOut { get; }

    /// <summary>
    /// Gets the exception type observed for a failed or timed-out request.
    /// </summary>
    /// <remarks>
    /// This value is <see langword="null"/> for successful requests.
    /// </remarks>
    public string? ErrorType { get; }

    /// <summary>
    /// Gets the exception message observed for a failed or timed-out request.
    /// </summary>
    /// <remarks>
    /// This value is <see langword="null"/> for successful requests.
    /// </remarks>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Creates a timing result for a request that completed successfully.
    /// </summary>
    /// <param name="startedAt">
    /// The UTC date and time at which the request attempt started.
    /// </param>
    /// <param name="elapsed">
    /// The amount of time taken by the request attempt.
    /// </param>
    /// <returns>A successful request timing result.</returns>
    public static RequestTiming Success(DateTimeOffset startedAt, TimeSpan elapsed)
    {
        return new RequestTiming(
            startedAt,
            elapsed,
            isSuccessful: true,
            isFailed: false,
            isTimedOut: false,
            errorType: null,
            errorMessage: null);
    }

    /// <summary>
    /// Creates a timing result for a request that failed with an exception
    /// other than a timeout.
    /// </summary>
    /// <param name="startedAt">
    /// The UTC date and time at which the request attempt started.
    /// </param>
    /// <param name="elapsed">
    /// The amount of time taken by the request attempt.
    /// </param>
    /// <param name="exception">
    /// The exception raised by the request attempt.
    /// </param>
    /// <returns>A failed request timing result.</returns>
    public static RequestTiming Failure(
        DateTimeOffset startedAt,
        TimeSpan elapsed,
        Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return new RequestTiming(
            startedAt,
            elapsed,
            isSuccessful: false,
            isFailed: true,
            isTimedOut: false,
            errorType: exception.GetType().Name,
            errorMessage: exception.Message);
    }

    /// <summary>
    /// Creates a timing result for a request that exceeded its configured timeout.
    /// </summary>
    /// <param name="startedAt">
    /// The UTC date and time at which the request attempt started.
    /// </param>
    /// <param name="elapsed">
    /// The amount of time taken before the timeout was observed.
    /// </param>
    /// <param name="exception">
    /// The timeout-related exception raised by the request attempt.
    /// </param>
    /// <returns>A timed-out request timing result.</returns>
    public static RequestTiming Timeout(
        DateTimeOffset startedAt,
        TimeSpan elapsed,
        Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return new RequestTiming(
            startedAt,
            elapsed,
            isSuccessful: false,
            isFailed: false,
            isTimedOut: true,
            errorType: exception.GetType().Name,
            errorMessage: exception.Message);
    }
}