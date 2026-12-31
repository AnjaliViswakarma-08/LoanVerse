using Microsoft.EntityFrameworkCore;
using FluentValidation;
using AutoMapper;
using LoanVerse.Mappings;
using LoanVerse.Validators;
using LoanVerse.Data;
using LoanVerse.Services;
using LoanVerse.Repositories;
using LoanVerse.Services.Interfaces;
using LoanVerse.Repositories.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

//Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
//Database Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ILoanProductRepository, LoanProductRepository>();
builder.Services.AddScoped<ILoanProductService, LoanProductService>();
builder.Services.AddScoped<ILoanApplicationRepository, LoanApplicationRepository>();
builder.Services.AddScoped<ILoanApplicationService, LoanApplicationService>();
builder.Services.AddScoped<ILoanOfficerRepository, LoanOfficerRepository>();
builder.Services.AddScoped<ILoanOfficerService, LoanOfficerService>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IDisbursementRepository, DisbursementRepository>();
builder.Services.AddScoped<ILoanApprovalService, LoanApprovalService>();
builder.Services.AddScoped<IDisbursementService, DisbursementService>();
builder.Services.AddScoped<IRepaymentRepository, RepaymentRepository>();
builder.Services.AddScoped<IRepaymentService, RepaymentService>();
builder.Services.AddScoped<ICibilKycRepository, CibilKycRepository>();
builder.Services.AddScoped<ICibilKycService, CibilKycService>();
builder.Services.AddScoped<IFeedbackRepository, FeedbackRepository>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IContactUsRepository, ContactUsRepository>();
builder.Services.AddScoped<IContactUsService, ContactUsService>();

//Automapper
builder.Services.AddAutoMapper(
    cfg => { },
    typeof(CustomerMappingProfile).Assembly
);

//FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CustomerRegistrationValidator>();

var app = builder.Build();

await DbInitializer.SeedInitialAdminAsync(app.Services, app.Configuration);
await DbInitializer.SeedInitialLoanOfficerAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
