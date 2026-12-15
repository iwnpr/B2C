using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using B2C.API.V1.Controllers.Utils;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Domain.Abstract;
using Domain.Concrete;
using Domain.Data;
using Domain.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog;
using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace B2C.API
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
            Log.Logger = new LoggerConfiguration().ReadFrom.Configuration(configuration).CreateLogger();
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDbContext<BureauUsersContext>(o => o.UseSqlServer(Configuration.GetConnectionString("bureauUsers")));
            services.AddDbContext<BureauWebUIContext>(o => o.UseSqlServer(Configuration.GetConnectionString("bureauWebUI")));
            services.AddDbContext<BureauSubjectsContext>(o => o.UseSqlServer(Configuration.GetConnectionString("bureauSubjects")));
            services.AddDbContext<BureauServicesContext>(o => o.UseSqlServer(Configuration.GetConnectionString("bureauServices")));

            services.AddTransient<IUsersRepository, UsersRepository>();
            services.AddTransient<IWebUiRepository, WebUiRepository>();
            services.AddTransient<ISubjectsRepository, SubjectsRepository>();
            services.AddTransient<IServicesRepository, ServicesRepository>();

            services.AddTransient<IMessageSender, MessageSender>(o => new MessageSender(Configuration.GetConnectionString("bureauServices")));
            services.AddTransient<IRedmineGate, RedmineGate>(o => new RedmineGate(Configuration, o.GetRequiredService<ILogger<RedmineGate>>()));
            services.AddTransient<IHeskGate, HeskGate>(o => new HeskGate(Configuration, o.GetRequiredService<ILogger<HeskGate>>()));
            services.AddTransient<IUserIdentification, UserIdentification>(o => new UserIdentification(Configuration.GetConnectionString("bureauUsers")));
            services.AddTransient<ITlService, TlService>(o => new TlService(Configuration, o.GetRequiredService<ILogger<TlService>>()));
            services.AddTransient<IScoringService, ScoringService>(o => new ScoringService());
            services.AddTransient<ICreditReportService, CreditReportService>(o => new CreditReportService());
            services.AddTransient<IPayService, PayService>(o => new PayService());
            services.AddTransient<IXsltTransformService, XsltTransformService>(o => new XsltTransformService());
            services.AddTransient<IHtml2PdfService, Html2PdfService>(o => new Html2PdfService());
            services.AddTransient<ICcchRequestService, CcchRequestService>(o => new CcchRequestService());
            services.AddTransient<IOrderAsyncSaver, OrderAsyncSaver>(o => new OrderAsyncSaver(Configuration.GetConnectionString("bureauServices"), o.GetRequiredService<ILogger<OrderAsyncSaver>>()));
            services.AddTransient<IWebUiService, WebUiService>(o => new WebUiService(Configuration.GetConnectionString("bureauWebUI"), o.GetRequiredService<ILogger<WebUiService>>()));
            services.AddTransient<IUsersService, UsersService>(o => new UsersService(Configuration.GetConnectionString("bureauUsers")));
            services.AddTransient<IHttpExchangeService, HttpExchange>(o => new HttpExchange());

            var secretKey = Configuration.GetValue<string>("Authentication:SecretKey");
            var signingKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = signingKey,
                        ValidateIssuer = true,
                        ValidIssuer = Configuration.GetValue<string>("Authentication:Issuer"),
                        ValidateAudience = true,
                        ValidAudience = Configuration.GetValue<string>("Authentication:Audience"),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    };
                });

            // Ограничиваем защищённые операции веб-кабинета до подтверждения почты.
            services.AddControllers(options => options.Filters.Add<ConfirmedEmailFilter>());
            services.AddProblemDetails();
            services.AddExceptionHandler<GlobalExceptionHandler>();
            services.AddApiVersioning(options =>
            {
                options.ReportApiVersions = true;
            })
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            });

            services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
            services.AddSwaggerGen(options =>
            {
                options.OperationFilter<SwaggerDefaultValues>();

                options.IncludeXmlComments(XmlCommentsFilePath);
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        Array.Empty<string>()
                    }
                });
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey
                });
            });

            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env, IApiVersionDescriptionProvider provider)
        {
            app.UseExceptionHandler();

            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                foreach (var description in provider.ApiVersionDescriptions)
                {
                    options.SwaggerEndpoint($"/swagger/{description.GroupName}/swagger.json",
                        description.GroupName.ToUpperInvariant());
                }
            });

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

        static string XmlCommentsFilePath
        {
            get
            {
                var basePath = AppContext.BaseDirectory;
                var fileName = typeof(Startup).GetTypeInfo().Assembly.GetName().Name + ".xml";
                return Path.Combine(basePath, fileName);
            }
        }
    }
}
