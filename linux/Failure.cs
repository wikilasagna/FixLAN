using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;

namespace FixLinux;

public static class Failure
{
    // Do not display exception messages, URLs, hostnames or local addresses.
    public static string Key(Exception error, bool cancelled)
    {
        if (cancelled) return "cancelled";
        for (Exception? e = error; e != null; e = e.InnerException)
        {
            if (e is AuthenticationException or HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError })
                return "tlsError";
            if (e is SocketException s)
                return s.SocketErrorCode switch {
                    SocketError.HostNotFound or SocketError.TryAgain or SocketError.NoData or SocketError.NoRecovery => "dnsError",
                    SocketError.NetworkUnreachable or SocketError.HostUnreachable or SocketError.NetworkDown
                        or SocketError.AddressNotAvailable or SocketError.HostDown => "noRoute",
                    SocketError.TimedOut => "timedOut",
                    _ => "serverError"
                };
            if (e is HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests }) return "limited";
            if (e is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError }) return "dnsError";
            if (e is InvalidDataException) return "badData";
            if (e is TimeoutException or OperationCanceledException) return "timedOut";
        }
        return error is IOException or HttpRequestException ? "serverError" : "testFailed";
    }
}
