using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.Interfaces;
using TeamTask.Api.Middleware;
using TeamTask.Api.Repositories;
using TeamTask.Api.Services;
using TeamTask.Api.Exceptions;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddOpenApi();

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IWorkItemRepository, WorkItemRepository>();
builder.Services.AddScoped<IWorkItemService, WorkItemService>();
builder.Services.AddScoped<ISubTaskRepository, SubTaskRepository>();
builder.Services.AddScoped<ISubTaskService, SubTaskService>();
builder.Services.AddScoped<IWorkloadRepository, WorkloadRepository>();
builder.Services.AddScoped<IWorkloadService, WorkloadService>();


builder.Services.AddHttpContextAccessor();


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "TeamTask API v1");
    });
}

app.UseHttpsRedirection();
app.UseExceptionHandler();
app.UseMiddleware<CurrentUserMiddleware>();
app.MapControllers();

app.Run();