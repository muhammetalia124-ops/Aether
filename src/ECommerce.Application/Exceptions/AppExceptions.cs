namespace ECommerce.Application.Exceptions;

public class AppException : Exception
{
    public int StatusCode { get; }
    public AppException(string message, int statusCode = 400) : base(message) => StatusCode = statusCode;
}

public class NotFoundException : AppException
{
    public NotFoundException(string message = "Kayit bulunamadi.") : base(message, 404) { }
}

public class ValidationException : AppException
{
    public ValidationException(string message) : base(message, 400) { }
}

public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "Yetkisiz islem.") : base(message, 401) { }
}

public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "Bu islem icin yetkiniz yok.") : base(message, 403) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message) : base(message, 409) { }
}

public class TooManyRequestsException : AppException
{
    public TooManyRequestsException(string message) : base(message, 429) { }

    public static TooManyRequestsException Locked(TimeSpan remaining) =>
        new($"Cok fazla hatali deneme. Lutfen {Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes))} dakika sonra tekrar deneyin.");
}
