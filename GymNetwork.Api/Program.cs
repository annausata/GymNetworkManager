using GymNetwork.Api.Data;
using GymNetwork.Api.Models;
using GymNetwork.Api.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<SubscriptionService>();

builder.Services.AddScoped<IRepository<Member>>(provider =>
    new JsonRepository<Member>("members.json"));

builder.Services.AddScoped<IRepository<Subscription>>(provider =>
    new JsonRepository<Subscription>("subscriptions.json"));

builder.Services.AddScoped<IRepository<Gym>>(provider =>
    new JsonRepository<Gym>("gyms.json"));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();