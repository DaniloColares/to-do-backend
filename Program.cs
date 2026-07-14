using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("TodoDb")));

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseHttpsRedirection();

var todos = app.MapGroup("/api/todos").WithTags("Todos");

todos.MapGet("/", async (TodoDbContext db) =>
    await db.Todos.OrderByDescending(t => t.CriadoEm).ToListAsync());

todos.MapGet("/{id:int}", async (int id, TodoDbContext db) =>
    await db.Todos.FindAsync(id) is { } todo ? Results.Ok(todo) : Results.NotFound());

todos.MapPost("/", async (TodoItemInput input, TodoDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(input.Titulo))
    {
        return Results.BadRequest(new { erro = "Titulo é obrigatório." });
    }

    var todo = new TodoItem
    {
        Titulo = input.Titulo,
        Descricao = input.Descricao,
        Concluida = input.Concluida ?? false,
    };

    db.Todos.Add(todo);
    await db.SaveChangesAsync();
    return Results.Created($"/api/todos/{todo.Id}", todo);
});

todos.MapPut("/{id:int}", async (int id, TodoItemInput input, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo is null)
    {
        return Results.NotFound();
    }

    if (string.IsNullOrWhiteSpace(input.Titulo))
    {
        return Results.BadRequest(new { erro = "Titulo é obrigatório." });
    }

    todo.Titulo = input.Titulo;
    todo.Descricao = input.Descricao;
    todo.Concluida = input.Concluida ?? todo.Concluida;

    await db.SaveChangesAsync();
    return Results.Ok(todo);
});

todos.MapDelete("/{id:int}", async (int id, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo is null)
    {
        return Results.NotFound();
    }

    db.Todos.Remove(todo);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();

record TodoItemInput(string Titulo, string? Descricao, bool? Concluida);
