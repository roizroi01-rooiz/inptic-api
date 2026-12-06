using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using GestionApp.Data;

namespace GestionApp
{
    public record RegisterRequest(string Nom, string Email, string MotDePasse);
    public record LoginRequest(string Email, string MotDePasse);

    public static class ApiServer
    {
        private const string SUPABASE_URL = "https://umsmvrtomushsrxgkjg.supabase.co"; 
        
        // ⚠️ NOUVELLE CLÉ SECRÈTE INTÉGRÉE ICI
        private const string SUPABASE_KEY = "sb_secret_E73TSx08d0T0PwePYKxXZQ_kTnIyhEy"; 
        
        private const string BUCKET = "pdf"; // Vérifiez bien qu'il n'y a pas de "s" à la fin

        public static void MapRoutes(WebApplication app)
        {
            var api = app.MapGroup("/api");

            api.MapPost("/auth/register", (RegisterRequest req) => {
                if (Database.EmailExists(req.Email)) return Results.Conflict("Email déjà utilisé.");
                Database.CreateUser(req.Nom, req.Email, req.MotDePasse);
                return Results.Ok();
            });

            api.MapPost("/auth/login", (LoginRequest req) => {
                var user = Database.Authenticate(req.Email, req.MotDePasse);
                return user == null ? Results.Unauthorized() : Results.Ok(new { token = "ok", utilisateur = user });
            });

            api.MapGet("/users", () => Results.Ok(Database.GetUsers()));

            // --- ENVOI PDF VERS SUPABASE ---
            api.MapPost("/documents/upload", async (HttpRequest request) => {
                var form = await request.ReadFormAsync();
                var file = form.Files.GetFile("file");
                if (file == null) return Results.BadRequest("Aucun fichier.");

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", SUPABASE_KEY);
                var content = new MultipartFormDataContent();
                content.Add(new StreamContent(file.OpenReadStream()), "file", file.FileName);

                var res = await client.PostAsync($"{SUPABASE_URL}/storage/v1/object/{BUCKET}/{file.FileName}", content);
                return res.IsSuccessStatusCode ? Results.Ok() : Results.Problem("Erreur d'envoi vers Supabase.");
            });

            // --- LISTE DES PDF ---
            api.MapGet("/documents", async () => {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", SUPABASE_KEY);
                var payload = new { prefix = "", limit = 100, offset = 0 };
                var res = await client.PostAsJsonAsync($"{SUPABASE_URL}/storage/v1/object/list/{BUCKET}", payload);
                
                if (res.IsSuccessStatusCode) {
                    var json = await res.Content.ReadAsStringAsync();
                    var files = System.Text.Json.JsonSerializer.Deserialize<List<SupabaseFile>>(json);
                    var names = new List<string>();
                    foreach (var f in files) names.Add(f.name);
                    return Results.Ok(names);
                }
                return Results.Ok(new List<string>());
            });

            // --- TELECHARGEMENT PDF ---
            api.MapGet("/documents/{fileName}", (string fileName) => {
                return Results.Redirect($"{SUPABASE_URL}/storage/v1/object/public/{BUCKET}/{fileName}");
            });
        }
        class SupabaseFile { public string name { get; set; } }
    }
}
