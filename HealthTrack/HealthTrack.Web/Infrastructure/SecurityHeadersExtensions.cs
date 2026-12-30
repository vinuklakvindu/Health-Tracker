namespace HealthTrack.Web.Infrastructure;

public static class SecurityHeadersExtensions
{
    /// <summary>
    /// Tells the browser to run only our own scripts, never to show the site inside a frame
    /// and not to keep copies of pages that hold health data.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, IHostEnvironment environment)
    {
        // Visual Studio's hot reload talks to the page over a web socket.
        var connect = environment.IsDevelopment() ? "'self' ws: wss: http://localhost:* https://localhost:*" : "'self'";
        var policy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; "
            + $"connect-src {connect}; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers["Content-Security-Policy"] = policy;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "same-origin";
            context.Response.OnStarting(() =>
            {
                if (context.User.Identity?.IsAuthenticated == true) headers["Cache-Control"] = "no-store";
                return Task.CompletedTask;
            });
            await next();
        });
    }
}
