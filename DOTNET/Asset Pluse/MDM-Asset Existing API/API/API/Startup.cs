
using API.CustomeFilter;
using API.Exceptions;
using API.Extension;
using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MSEDCL;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.WorkFlowMapping;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.ConfigurationManagement;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Web;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Providers.AdapterFactory;
using Providers.AdapterSource;
using Providers.Common.DTO;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using Providers.Utility;
using Quartz;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;
using WS_NotificationService;


namespace API
{
    public class Startup
    {
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
        public void ConfigureServices(IServiceCollection services)
        {
            //var cultureInfo = new System.Globalization.CultureInfo("en-IN");

            //cultureInfo.DateTimeFormat.ShortTimePattern = "HH:mm";
            //cultureInfo.DateTimeFormat.LongTimePattern = "HH:mm:ss";
            //cultureInfo.DateTimeFormat.ShortDatePattern = "dd-MM-yyyy";
            //cultureInfo.DateTimeFormat.LongDatePattern = "dd-MM-yyyy HH:mm:ss";

            //System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            //System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
            //services.Configure<RequestLocalizationOptions>(options =>
            //{
            //    options.DefaultRequestCulture = new RequestCulture(cultureInfo);
            //    options.SupportedCultures = new[] { cultureInfo };
            //    options.SupportedUICultures = new[] { cultureInfo };
            //});

            //Keycloack Setting 
            services.Configure<KCAuthDetails>(Configuration.GetSection("KCAuthDetails"));
            var kcAuthSettings = Configuration.GetSection("KCAuthDetails").Get<KCAuthDetails>();
            //Sandeep : for Authorization
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = kcAuthSettings.Authority;
                options.Audience = kcAuthSettings.Audience;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = kcAuthSettings.Authority,
                    ValidAudience = kcAuthSettings.Audience
                };
            })
            .AddJwtBearer("SimpleJwt", options =>
             {
                 options.RequireHttpsMetadata = false;
                 options.TokenValidationParameters = new TokenValidationParameters
                 {
                     ValidateIssuer = true,
                     ValidateAudience = true,
                     ValidateLifetime = true,
                     ValidateIssuerSigningKey = true,
                     ValidIssuer = Configuration["Jwt:Issuer"],
                     ValidAudience = Configuration["Jwt:Audience"],
                     IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration["Jwt:Key"]))
                 };
             });
            services.AddAuthorization(options =>
            {
                /*Sandeep added to implement the authoration 
                 options.DefaultPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()  // Require authentication for all requests
                .Build();
                 */
                options.DefaultPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()  // Require authentication for all requests
                .Build();
                //sandeep add policy to view/ add
                options.AddPolicy("MI-View", policy => policy.RequireClaim("user-claims", "MI-View"));
                options.AddPolicy("MI-Add", policy => policy.RequireClaim("user-claims", "MI-Add"));
                options.AddPolicy("M-View", policy => policy.RequireClaim("user-claims", "Meter-View"));
            });
            //Adding Custom Action filter to implement Uppcase Json Result
            services.AddScoped<UpperCaseJsonResultFilter>();
            services.AddScoped<IMDMSyncRepository, MDMSyncRepository>();
            services.AddScoped<IMDMSyncServices, MDMSyncServices>();
            services.AddScoped<IChangeLogService, ChangeLogService>();
            services.AddScoped<IChangeLogRepository, ChangeLogRepository>();
            services.AddScoped<ICommonService, CommonService>();
            services.AddScoped<InitialMasterService, InitialMasterService>();

            services.AddScoped<ConsumerknoAdapter>();
            services.AddScoped<ConsumerOnboardedAdapter>();
            services.AddScoped<MeterInstallationSyncAdapter>();
            services.AddScoped<UPPCLCommonAdapter>();
            services.AddScoped<MeterAdapter>();
            services.AddScoped<WFMKnoUpdateAdapter>();
            services.AddScoped<IAdapterFactory, AdapterFactory>();


            services.AddScoped<ImdmMtrngModeService, mdmMtrngModeService>();
            services.AddScoped<IMtrngModeMDM, MtrngModeMDMRepository>();

            services.Configure<CustomeFilter.IpWhitelistSettings>(
       Configuration.GetSection("IpWhitelist"));

            services.AddScoped<IpWhitelistFilter>();

            services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                options.JsonSerializerOptions.AllowTrailingCommas = true;

                options.JsonSerializerOptions.Converters.Add(new InstallationTypeConverter());//specific
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());//generic
                options.JsonSerializerOptions.Converters.Add(new CustomDataTableConverter());

                options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

                //options.JsonSerializerOptions.IgnoreNullValues = true;
                //options.JsonSerializerOptions.PropertyNamingPolicy = new UpperCaseNamingPolicy();
                //options.JsonSerializerOptions.Converters.Add(new CustomDateTimeConverter("yyyy-MM-ddTHH:mm:sszzz"));

            });
            // Add this to suppress model validation errors - to diable the custome error of 400 validation errors



            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.SuppressModelStateInvalidFilter = true;
            });


            services.AddSingleton<TenantConfigurationStore>();

            services.AddSingleton(sp =>
            {
                TenantConfigurationStore tenantConfigurationStore = sp.GetRequiredService<TenantConfigurationStore>();
                ApplicationUser user = new ApplicationUser(1, "Arun", null, 1, true);
                user.Configuration = tenantConfigurationStore.GetTenantConfiguration(user.TenantID.ToString());
                return user;
            });
            //AssetDataStoreContext
            services.AddSingleton<AssetDataStoreContext>(sp =>
    new AssetDataStoreContext(Configuration.GetConnectionString("DefaultConnection")));

            AssetStoreContext assetStoreContext = new AssetStoreContext(Configuration.GetConnectionString("DefaultConnection"), DataStoreContext.ConnectionTypes.postgres,Configuration.GetConnectionString("DefaultConnectionReadOnly"));

            services.AddSingleton(typeof(AssetStoreContext), assetStoreContext);

            services.AddSingleton(typeof(MeterAllocationWorkFlow));

            services.AddSingleton(typeof(MeterInstallationWorkFlow));

            services.AddSingleton(typeof(MasterDataConfiguration));

            services.AddSingleton(typeof(ReadConfigurationfile));

            services.AddSingleton(typeof(AssetTemplatesInfo));

            services.AddSingleton(typeof(NotificationConfigurations));

            services.Configure<SysConfiguration>(Configuration.GetSection("SysConfiguration"));
            //NSC Configuration
            services.Configure<NSCConfiguration>(Configuration.GetSection("SysConfiguration"));

            services.AddHttpClient<RestClientHelper>();
            //Added: Register Service in Startup.cs in OAuth
            services.AddHttpClient<IAuthService, AuthService>();
            //Added by for Integration with Consumer
            ConsumerStoreContext consumerStoreContext = new ConsumerStoreContext(Configuration.GetConnectionString("ConsumerPortalConnection"), DataStoreContext.ConnectionTypes.postgres,Configuration.GetConnectionString("ConsumerPortalConnectionReadOnly"));

            services.AddSingleton(typeof(ConsumerStoreContext), consumerStoreContext);

            KeyKlockStoreContext keyklockStoreContext = new KeyKlockStoreContext(Configuration.GetConnectionString("PowerIdentityConnection"), DataStoreContext.ConnectionTypes.postgres, Configuration.GetConnectionString("PowerIdentityConnectionReadOnly"));
            services.AddSingleton(typeof(KeyKlockStoreContext), keyklockStoreContext);


            NotificationStoreContext notificationStoreContext = new NotificationStoreContext(Configuration.GetConnectionString("NotificationConnection"), DataStoreContext.ConnectionTypes.postgres);
            services.AddSingleton(typeof(NotificationStoreContext), notificationStoreContext);

            MdmsStoreContext MdmsStoreContext = new MdmsStoreContext(Configuration.GetConnectionString("MDMPortalConnection"), DataStoreContext.ConnectionTypes.postgres, Configuration.GetConnectionString("MDMPortalConnectionReadOnly"));
            services.AddSingleton(typeof(MdmsStoreContext), MdmsStoreContext);


            new Providers.DependencyRegistration().Register(services);
            new WS_NotificationService.DependencyRegistration().Register(services);
            new BusinessIntelligence.DependencyRegistration().Register(services);


            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "API", Version = "v1" });
                c.AddSecurityDefinition("bearerAuth", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "JWT Authorization header using the Bearer scheme."
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "bearerAuth" }
                        },
                        new string[] {}
                    }
                });
            });
            //Sandeep: Cross url supported
            services.AddCors(o => o.AddPolicy("MyPolicy", builder =>
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                }));


            services.Configure<SchedulerApiUrl>(Configuration.GetSection("SchedulingApi"));

            services.AddHttpClient();

            //Add Job scheduler
            services.AddSchedulerQuartz(Configuration);

            services.AddHostedService<SchedulerService>();
            services.AddHttpContextAccessor();

            // SAP Integration Configuration
            services.Configure<Dictionary<string, DataPostConfiguration>>(
                Configuration.GetSection("sapIntegration"));

            services.AddHttpClient<ISapRequestService, SapRequestService>();
            services.AddScoped<IMDMSyncRepository, MDMSyncRepository>();
            services.AddScoped<IChangeLogRepository, ChangeLogRepository>();

            // ADD THIS ??
            services.AddScoped<ISapRequestRepository, SapRequestRepository>();
            services.AddScoped<IDeviceService, DeviceService>();
            services.AddScoped<IDeviceRepository, DeviceRepository>();
            services.AddScoped<IOnMIntegrationService, OnMIntegrationService>();
            services.AddScoped<IOnMRepository, OnMRepository>();
        }



        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "API v1");
                    c.DocExpansion(DocExpansion.None);
                });
            }

            app.UseMiddleware<ExceptionMiddleware>();

            app.UseRouting();
            //Authorization
            app.UseAuthentication();
            app.UseAuthorization();


            app.UseCors("MyPolicy");
            app.UseSession();
            app.UseEndpoints(endpoints =>
            {
                //Commented for implementation of authentication with customize attribute 
                endpoints.MapControllers();
                //Added for implemetation of authentication to all controller
                //endpoints.MapControllers().RequireAuthorization();

            });

            app.UseCors(options => options.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
        }
    }
}
