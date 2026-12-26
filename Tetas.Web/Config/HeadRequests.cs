namespace Tetas.Web.Config
{
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Http;
    using System.IO;

    public static class HeadRequests
    {
        public static void UseHeadRequests(this IApplicationBuilder app)
        {
            app.Use(async (context, next) =>
            {
                if (!HttpMethods.IsHead(context.Request.Method))
                {
                    await next();
                    return;
                }

                var body = context.Response.Body;
                context.Request.Method = HttpMethods.Get;
                context.Response.Body = Stream.Null;
                try
                {
                    await next();
                }
                finally
                {
                    context.Request.Method = HttpMethods.Head;
                    context.Response.Body = body;
                }
            });
        }
    }
}
