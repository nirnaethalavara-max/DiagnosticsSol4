using System;
using System.Windows;
using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Refit;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;

namespace ClientDiagnostics;

public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var serviceCollection = new ServiceCollection();
        ConfigureServices(serviceCollection);

        ServiceProvider = serviceCollection.BuildServiceProvider();

        // 1. Атрымліваем сэрвісы навігацыі і токенаў
        var navigationService = ServiceProvider.GetRequiredService<INavigationService>();
        var tokenStorage = ServiceProvider.GetRequiredService<ITokenStorage>();

        // 2. Правяраем токен лакальна БЕЗ запытаў да сервера
        string? token = tokenStorage.GetToken();

        if (!string.IsNullOrEmpty(token))
        {
            // Калі токен ёсць, адразу адкрываем спіс
            navigationService.NavigateTo<PatientsListViewModel>();
        }
        else
        {
            // Калі токену няма (першы ўваход), адразу адкрываем рэгістрацыю
            navigationService.NavigateTo<RegisterViewModel>();
        }

        // 3. Толькі цяпер паказваем акно карыстальніку
        var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }


    private void ConfigureServices(IServiceCollection services)
    {
        // Дадаём лагіраванне
        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // БЯСПЕЧНЫ РЭЛІЗНЫ АДРАС ДЛЯ ЛАКАЛЬНАГА ІНСТАЛЯТАРА: http://localhost:5123/
        var baseUri = new Uri("http://localhost:5123/");

        // Фабрычны метад для стварэння HttpClient з падтрымкай AuthHeaderHandler і ігнараваннем памылак SSL/сеткі
        HttpClient CreateSecureLocalClient(IServiceProvider sp)
        {
            var tokenStorage = sp.GetRequiredService<ITokenStorage>();

            var httpHandler = new HttpClientHandler
            {
                // Гарантуе, што лакальныя палітыкі бяспекі Windows не заблакуюць запыт да localhost
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };

            var authHandler = new AuthHeaderHandler(tokenStorage)
            {
                InnerHandler = httpHandler
            };

            return new HttpClient(authHandler) { BaseAddress = baseUri };
        }

        // Рэгістрацыя API праз самастойны HttpClient (з убудаваным AuthHeaderHandler)
        services.AddSingleton<IDictionaryApi>(sp => RestService.For<IDictionaryApi>(CreateSecureLocalClient(sp)));
        services.AddSingleton<IDiagnosticApi>(sp => RestService.For<IDiagnosticApi>(CreateSecureLocalClient(sp)));

       


        services.AddSingleton<IAuditApi>(sp => RestService.For<IAuditApi>(CreateSecureLocalClient(sp)));

        // Рэгістрацыя астатніх сэрвісаў захоўвання і сесіі
        services.AddSingleton<ITokenStorage, SecureTokenStorage>();
        services.AddSingleton<IUserSession, UserSession>();

        // Рэгістрацыя апрацоўшчыка для Refit-кліентаў (дзе выкарыстоўваецца DI-кантэйнер)
        services.AddTransient<AuthHeaderHandler>();

        // Налада апрацоўшчыка для канвеера Refit (ігнараванне SSL)
        var refitHttpHandler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        var jsonOptions = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true, // Ігнаруем розніцу паміж вялікімі і малымі літарамі
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
        };
        var refitSettings = new Refit.RefitSettings
        {
            ContentSerializer = new Refit.SystemTextJsonContentSerializer(jsonOptions)
        };

        services.AddRefitClient<IAuthApi>()
                .ConfigureHttpClient(c => c.BaseAddress = baseUri)
                .ConfigurePrimaryHttpMessageHandler(() => refitHttpHandler);

        services.AddRefitClient<IPatientsApi>()
                .ConfigureHttpClient(c => c.BaseAddress = baseUri)
                .AddHttpMessageHandler<AuthHeaderHandler>()
                .ConfigurePrimaryHttpMessageHandler(() => refitHttpHandler);

        // Брокеры і сэрвісы логікі
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<ISessionManager, SessionManager>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IApplicationState, ApplicationState>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IDispatcherService, DispatcherService>();
        services.AddScoped<AdminReferenceService>();

        // ViewModels
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<PatientsListViewModel>();
        services.AddTransient<AddPatientViewModel>();
        services.AddTransient<PatientCardViewModel>();
        services.AddTransient<AdminViewModel>();
        services.AddTransient<AuditLogViewModel>();
        services.AddTransient<EditReferenceViewModel>();

        // Галоўнае вакно
        services.AddTransient<MainWindow>();

        services.AddRefitClient<IAdminReferenceApi>(refitSettings) // Перадаём налады серыялізацыі!
        .ConfigureHttpClient(c => c.BaseAddress = baseUri)
        .AddHttpMessageHandler<AuthHeaderHandler>() // Падключаем аўтарызацыю
        .ConfigurePrimaryHttpMessageHandler(() => refitHttpHandler); // Ігнаруем SSL памылкі
    }
}
