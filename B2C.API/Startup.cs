using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Swagger;
using Domain.Abstract;
using Domain.Concrete;
using Domain.Data;
using Domain.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Serilog;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.PlatformAbstractions;
using Swashbuckle.AspNetCore.SwaggerGen;
using static Microsoft.AspNetCore.Mvc.CompatibilityVersion;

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

        // This method gets called by the runtime. Use this method to add services to the container.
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
            services.AddTransient<IRedmineGate, RedmineGate>(o => new RedmineGate(Configuration));
			services.AddTransient<IUserIdentification, UserIdentification>(o => new UserIdentification(Configuration.GetConnectionString("bureauUsers")));
            services.AddTransient<ITlService, TlService>(o => new TlService(Configuration));
            services.AddTransient<IScoringService, ScoringService>(o => new ScoringService());
            services.AddTransient<ICreditReportService, CreditReportService>(o => new CreditReportService());
            services.AddTransient<IPayService, PayService>(o => new PayService());
            services.AddTransient<IXsltTransformService, XsltTransformService>(o => new XsltTransformService());
            services.AddTransient<IHtml2PdfService, Html2PdfService>(o => new Html2PdfService());
            services.AddTransient<ICcchRequestService, CcchRequestService>(o => new CcchRequestService());
            services.AddTransient<IOrderAsyncSaver, OrderAsyncSaver>(o => new OrderAsyncSaver(Configuration.GetConnectionString("bureauServices")));
            services.AddTransient<IWebUiService, WebUiService>(o => new WebUiService(Configuration.GetConnectionString("bureauWebUI")));
            services.AddTransient<IUsersService, UsersService>(o => new UsersService(Configuration.GetConnectionString("bureauUsers")));
            services.AddTransient<IHttpExchangeService, HttpExchange>(o => new HttpExchange());

            // secretKey contains a secret passphrase only your server knows
            var secretKey = Configuration.GetValue<string>("Authentication:SecretKey");
            var signingKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = true;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        // Валидация ключа безопасности
                        ValidateIssuerSigningKey = true,
                        // Установка ключа безопасности
                        IssuerSigningKey = signingKey,
                        // Указывает, будет ли валидироваться издатель при валидации токена
                        ValidateIssuer = true,
                        // Строка, представляющая издателя
                        ValidIssuer = Configuration.GetValue<string>("Authentication:Issuer"),
                        // Будет ли валидироваться потребитель токена
                        ValidateAudience = true,
                        // Установка потребителя токена
                        ValidAudience = Configuration.GetValue<string>("Authentication:Audience"),
                        // Будет ли валидироваться время существования
                        ValidateLifetime = true,
                        // If you want to allow a certain amount of clock drift, set that here:
                        ClockSkew = TimeSpan.Zero
                    };
                });

            // the sample application always uses the latest version, but you may want an explicit version such as Version_2_2
            // note: Endpoint Routing is enabled by default; however, if you need legacy style routing via IRouter, change it to false
            services.AddMvc(options => options.EnableEndpointRouting = true).SetCompatibilityVersion(Latest);
            services.AddApiVersioning(
                options =>
                {
                    // reporting api versions will return the headers "api-supported-versions" and "api-deprecated-versions"
                    options.ReportApiVersions = true;
                });
            services.AddVersionedApiExplorer(
                options =>
                {
                    // add the versioned api explorer, which also adds IApiVersionDescriptionProvider service
                    // note: the specified format code will format the version as "'v'major[.minor][-status]"
                    options.GroupNameFormat = "'v'VVV";

                    // note: this option is only necessary when versioning by url segment. the SubstitutionFormat
                    // can also be used to control the format of the API version in route templates
                    options.SubstituteApiVersionInUrl = true;
                });
            services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
            services.AddSwaggerGen(
                options =>
                {
                    // add a custom operation filter which sets default values
                    options.OperationFilter<SwaggerDefaultValues>();

                    // integrate xml comments
                    options.IncludeXmlComments(XmlCommentsFilePath);
                    options.AddSecurityRequirement(new Dictionary<string, IEnumerable<string>> { { "Bearer", new string[] { } } });
                    options.AddSecurityDefinition("Bearer", new ApiKeyScheme()
                    {
                        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                        Name = "Authorization",
                        In = "header",
                        Type = "apiKey"
                    });
                    //https://stackoverflow.com/questions/46071513/swagger-error-conflicting-schemaids-duplicate-schemaids-detected-for-types-a-a  !!!TODO
                    //options.CustomSchemaIds(i => i.FullName);
                    

                });

            /*  Старый вариант:
            services.AddMvc();

            // Register the Swagger generator, defining one or more Swagger documents
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new Info
                {
                    Version = "v1",
                    Title = "B2C API",
                    Contact = new Contact { Name= "Чепланов Андрей", Email = "a.cheplanov@rs-cb.ru" },
                    Description = "Мы хотим, чтобы наш API был простым и понятным. " +
                                  "Если у вас есть мысли или идеи, как помочь нам " +
                                  "сделать это - не стеснятейсь писать нам. Мы " +
                                  "постараемся учесть все пожелания." + Environment.NewLine +
                                  "Вы также можете связаться с нами, если вам нужна " +
                                  "помощь эксперта." + Environment.NewLine + Environment.NewLine +
                                  "Для работы с нашим API необходимо получить действительный " +
                                  "ключ (токен) вызовом Account/Login и включать " +
                                  "его в заголовок всех последующих запросов."
                });

                c.AddSecurityRequirement(new Dictionary<string, IEnumerable<string>>() { { "Bearer", new string[] { } } });

                // Set the comments path for the Swagger JSON and UI.
                var basePath = AppContext.BaseDirectory;
                var xmlPath = Path.Combine(basePath, "b2c.api.xml");
                c.IncludeXmlComments(xmlPath);

                c.AddSecurityDefinition("Bearer", new ApiKeyScheme()
                {
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    In = "header",
                    Type = "apiKey"
                });
            });
            */

            //Для получения удаленного адреса клиента (https://dejanstojanovic.net/aspnet/2018/july/how-to-get-client-ip-address-in-aspnet-core-2/)
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IHostingEnvironment env, ILoggerFactory loggerFactory, IApiVersionDescriptionProvider provider)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseSwagger();
            app.UseSwaggerUI(
                options =>
                {
                    // build a swagger endpoint for each discovered API version
                    foreach (var description in provider.ApiVersionDescriptions)
                    {
                        options.SwaggerEndpoint($"/swagger/{description.GroupName}/swagger.json",
                            description.GroupName.ToUpperInvariant());
                    }
                });

            /* так было
            // Enable middleware to serve generated Swagger as a JSON endpoint.
            app.UseSwagger();

            // Enable middleware to serve swagger-ui (HTML, JS, CSS, etc.), specifying the Swagger JSON endpoint.
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
            });
            */

            // logging http://anthonygiretti.com/2018/11/19/common-features-in-asp-net-core-2-1-webapi-logging/ - инструкция по подключению SERILOG
            loggerFactory.AddSerilog();

            app.UseMvc();
        }

        static string XmlCommentsFilePath
        {
            get
            {
                var basePath = PlatformServices.Default.Application.ApplicationBasePath;
                var fileName = typeof(Startup).GetTypeInfo().Assembly.GetName().Name + ".xml";
                return Path.Combine(basePath, fileName);
            }
        }
    }
}
