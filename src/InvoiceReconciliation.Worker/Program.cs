using InvoiceReconciliation.Application;
using InvoiceReconciliation.Domain.Repositories;
using InvoiceReconciliation.Infrastructure.Persistence;
using InvoiceReconciliation.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options => options.ServiceName = "InvoiceReconciliation");

builder.Services.AddOptions<ReconciliationOptions>()
    .Bind(builder.Configuration.GetSection(ReconciliationOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<OutboxMaintenanceOptions>()
    .Bind(builder.Configuration.GetSection(OutboxMaintenanceOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

DapperConfiguration.Configure();
var commandTimeoutSeconds = builder.Configuration.GetValue("Database:CommandTimeoutSeconds", 30);
var sourceSettings = new SqlServerConnectionSettings(
    RequiredConnectionString(builder.Configuration, "ServerA"), commandTimeoutSeconds);
var destinationSettings = new SqlServerConnectionSettings(
    RequiredConnectionString(builder.Configuration, "ServerB"), commandTimeoutSeconds);

builder.Services.AddSingleton<ISourceOutboxRepository>(new SourceOutboxRepository(sourceSettings));
builder.Services.AddSingleton<IDestinationDocumentRepository>(new DestinationDocumentRepository(destinationSettings));
builder.Services.AddSingleton<IDestinationUnitOfWorkFactory>(new DestinationUnitOfWorkFactory(destinationSettings));

builder.Services.AddSingleton<DocumentReconciliationService>();
builder.Services.AddSingleton<OutboxMaintenanceService>();

builder.Services.AddHostedService<ReconciliationWorker>();
builder.Services.AddHostedService<OutboxMaintenanceWorker>();

builder.Build().Run();

static string RequiredConnectionString(IConfiguration configuration, string name) =>
    configuration.GetConnectionString(name)
    ?? throw new InvalidOperationException($"Connection string '{name}' is missing.");
