using System;

namespace B2C.API
{
    using Microsoft.AspNetCore.Mvc.ApiExplorer;
    using Microsoft.Extensions.Options;
    using Swashbuckle.AspNetCore.Swagger;
    using Swashbuckle.AspNetCore.SwaggerGen;

    /// <summary>
    /// Configures the Swagger generation options.
    /// </summary>
    /// <remarks>This allows API versioning to define a Swagger document per API version after the
    /// <see cref="IApiVersionDescriptionProvider"/> service has been resolved from the service container.</remarks>
    public class ConfigureSwaggerOptions : IConfigureOptions<SwaggerGenOptions>
    {
        private readonly IApiVersionDescriptionProvider _provider;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigureSwaggerOptions"/> class.
        /// </summary>
        /// <param name="provider">The <see cref="IApiVersionDescriptionProvider">provider</see> used to generate Swagger documents.</param>
        public ConfigureSwaggerOptions(IApiVersionDescriptionProvider provider)
        {
            _provider = provider;
        }

        /// <inheritdoc />
        public void Configure(SwaggerGenOptions options)
        {
            // add a swagger document for each discovered API version
            // note: you might choose to skip or document deprecated API versions differently
            foreach (var description in _provider.ApiVersionDescriptions)
            {
                options.SwaggerDoc(description.GroupName, CreateInfoForApiVersion(description));
            }
        }

        private static Info CreateInfoForApiVersion(ApiVersionDescription description)
        {
            var info = new Info
            {
                Version = description.ApiVersion.ToString(),
                Title = "B2C API",
                Contact = new Contact {Name = "Служба поддержки", Email = "it-support@rs-cb.ru"},
                Description = "Мы хотим, чтобы наш API был простым и понятным. " +
                              "Если у Вас есть предложения, как помочь нам " +
                              "сделать это - не стеснятейсь писать нам. Мы " +
                              "постараемся учесть все пожелания." + Environment.NewLine +
                              "Вы также можете связаться с нами, если вам нужна " +
                              "помощь эксперта." + Environment.NewLine + Environment.NewLine +
                              "Для работы с нашим API необходимо получить действительный " +
                              "ключ (токен) вызовом Account/Login и включать " +
                              "его в заголовок всех последующих запросов."
            };

            if (description.IsDeprecated)
            {
                info.Description += " This API version has been deprecated.";
            }

            return info;
        }
    }
}